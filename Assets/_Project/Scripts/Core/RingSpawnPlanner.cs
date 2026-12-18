using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Pure spawn planning for ring chamber waves (B4/B-2). A wave never
    /// spawns an enemy closer than <see cref="MinDistanceFromPlayer"/>
    /// to the player, closer than <see cref="MinDistanceFromDoor"/> to
    /// the chamber door segment (perimeter candidates and grid fallback
    /// alike), or without line of sight past the chamber
    /// obstacles, and never more than
    /// <see cref="RingMapGenerator.MaxSimultaneousPerWave"/> at once.
    ///
    /// Contract: perimeter candidates
    /// (<see cref="RingChamber.SpawnPoints"/>) are tried first, shuffled
    /// by the caller's seeded RNG. If they cannot fill the wave (player
    /// standing in a candidate dead zone), a deterministic grid scan of
    /// the chamber interior fills the rest by farthest-point selection.
    /// Separation between spawns relaxes last (1.2, then 0.9, then 0.6);
    /// player distance, door distance and line of sight never relax. For a 14x9
    /// chamber and count &lt;= 4 the full wave always fits wherever the
    /// player stands, which the adverse-position sweep test proves for
    /// every obstacle template; if a future smaller chamber broke that,
    /// fewer points are returned and gameplay must queue the remainder
    /// instead of spawning it unfairly.
    /// </summary>
    public static class RingSpawnPlanner
    {
        /// <summary>Minimum spawn distance from the player (B4, same as
        /// GameBalance.spawnMinDistance in the validated arena).</summary>
        public const float MinDistanceFromPlayer = 4f;

        /// <summary>Minimum distance from a spawn candidate to the
        /// chamber door segment, so spawns never block the gate.</summary>
        public const float MinDistanceFromDoor = 2f;

        /// <summary>Preferred separation between simultaneous spawns.</summary>
        public const float MinSeparation = 1.2f;

        // Spawn points keep this margin from chamber walls and obstacle
        // rects (largest enemy radius is 0.4).
        private const float SpawnClearance = 0.45f;
        private const float GridStep = 0.5f;

        /// <summary>
        /// Picks <paramref name="count"/> spawn points in a chamber for
        /// one wave. Deterministic for the same map, player position and
        /// RNG state. Contract: the player is inside the chamber (the
        /// B4 activation gate guarantees it before any wave spawns) and
        /// <paramref name="playerPos"/> is finite; a NaN or infinite
        /// position is a caller bug and throws instead of silently
        /// spawning nothing. Throws when count exceeds the simultaneous
        /// ceiling: bigger compositions must be chunked by
        /// <see cref="RingMapGenerator.EffectiveWaves"/> first.
        /// </summary>
        public static List<Float2> PickSpawnPoints(
            RingMap map, int chamberId, Float2 playerPos, int count,
            ref SplitMix64 rng)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));
            if (chamberId < 0 || chamberId >= map.Chambers.Length)
                throw new ArgumentException(
                    "Chamber " + chamberId + " does not exist in the ring.",
                    nameof(chamberId));
            if (count < 0 || count > RingMapGenerator.MaxSimultaneousPerWave)
                throw new ArgumentOutOfRangeException(
                    nameof(count),
                    "Spawn count must be 0.." +
                    RingMapGenerator.MaxSimultaneousPerWave + ".");
            if (float.IsNaN(playerPos.X) || float.IsNaN(playerPos.Y) ||
                float.IsInfinity(playerPos.X) ||
                float.IsInfinity(playerPos.Y))
                throw new ArgumentException(
                    "Player position must be finite.", nameof(playerPos));

            var chosen = new List<Float2>(count);
            if (count == 0)
                return chosen;

            RingChamber chamber = map.Chambers[chamberId];
            if (chamber == null || map.Doors == null ||
                chamber.DoorId < 0 || chamber.DoorId >= map.Doors.Length ||
                map.Doors[chamber.DoorId] == null)
                throw new ArgumentException(
                    "Chamber " + chamberId + " has no door; " +
                    "validate the map first.",
                    nameof(map));
            RingDoor door = map.Doors[chamber.DoorId];

            var candidates = new List<Float2>();
            foreach (Float2 candidate in chamber.SpawnPoints)
                if (IsEligible(chamber, door, playerPos, candidate))
                    candidates.Add(candidate);
            Shuffle(candidates, ref rng);
            foreach (Float2 candidate in candidates)
            {
                if (chosen.Count >= count)
                    break;
                if (SeparatedFromAll(candidate, chosen, MinSeparation))
                    chosen.Add(candidate);
            }
            if (chosen.Count >= count)
                return chosen;

            // Fallback: grid scan of the chamber interior, farthest-point
            // selection so reinforcements spread instead of stacking.
            var grid = new List<Float2>();
            for (float x = chamber.Rect.MinX + 0.6f;
                 x <= chamber.Rect.MaxX - 0.6f + 0.001f; x += GridStep)
            {
                for (float y = chamber.Rect.MinY + 0.6f;
                     y <= chamber.Rect.MaxY - 0.6f + 0.001f; y += GridStep)
                {
                    var point = new Float2(x, y);
                    if (IsEligible(chamber, door, playerPos, point))
                        grid.Add(point);
                }
            }
            FarthestPointFill(grid, chosen, count, playerPos, MinSeparation);
            if (chosen.Count >= count)
                return chosen;

            // The candidate picks may have blocked the last slot: retry
            // from scratch over the whole eligible pool before relaxing
            // separation at all.
            var pool = new List<Float2>(candidates);
            pool.AddRange(grid);
            chosen.Clear();
            FarthestPointFill(pool, chosen, count, playerPos, MinSeparation);
            if (chosen.Count >= count)
                return chosen;

            float[] relaxed = { 0.9f, 0.6f };
            foreach (float separation in relaxed)
            {
                FarthestPointFill(pool, chosen, count, playerPos, separation);
                if (chosen.Count >= count)
                    return chosen;
            }
            return chosen;
        }

        /// <summary>
        /// True when the segment from <paramref name="from"/> to
        /// <paramref name="to"/> crosses no obstacle rect. Touching an
        /// obstacle edge counts as blocked (conservative: a spawn the
        /// player cannot quite see is not a fair spawn).
        /// </summary>
        public static bool HasLineOfSight(
            Float2 from, Float2 to, IReadOnlyList<FloatRect> obstacles)
        {
            if (obstacles == null)
                throw new ArgumentNullException(nameof(obstacles));
            foreach (FloatRect obstacle in obstacles)
                if (SegmentHitsRect(from, to, obstacle))
                    return false;
            return true;
        }

        // Greedily adds points from the pool maximizing the minimum
        // distance to the player and to already chosen points, subject
        // to the separation floor. Deterministic: ties keep pool order.
        private static void FarthestPointFill(
            List<Float2> pool, List<Float2> chosen, int count,
            Float2 playerPos, float separation)
        {
            while (chosen.Count < count)
            {
                Float2 best = default(Float2);
                float bestScore = -1f;
                bool found = false;
                foreach (Float2 point in pool)
                {
                    if (!SeparatedFromAll(point, chosen, separation))
                        continue;
                    // Farthest-point sampling: spread from the points
                    // already chosen (the first pick is the farthest
                    // from the player). Scoring by player distance too
                    // would cluster spawns in the far corner of a
                    // line-of-sight wedge.
                    float score = Float2.Distance(point, playerPos);
                    if (chosen.Count > 0)
                    {
                        score = float.MaxValue;
                        foreach (Float2 other in chosen)
                            score = Math.Min(
                                score, Float2.Distance(point, other));
                    }
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = point;
                        found = true;
                    }
                }
                if (!found)
                    return;
                chosen.Add(best);
            }
        }

        private static bool IsEligible(
            RingChamber chamber, RingDoor door, Float2 playerPos, Float2 point)
        {
            if (float.IsNaN(point.X) || float.IsNaN(point.Y))
                return false;
            // Spawns never block the gate, whichever pool they come
            // from: the grid fallback obeys the same door distance as
            // the perimeter candidates (I-1).
            if (RingActivation.DistanceToSegment(
                    point, door.SegmentA, door.SegmentB) <
                MinDistanceFromDoor - 0.0001f)
                return false;
            if (point.X < chamber.Rect.MinX + SpawnClearance ||
                point.X > chamber.Rect.MaxX - SpawnClearance ||
                point.Y < chamber.Rect.MinY + SpawnClearance ||
                point.Y > chamber.Rect.MaxY - SpawnClearance)
                return false;
            // Written as !(>=) so a NaN distance can never slip a
            // candidate through (the player position itself is already
            // required finite by the caller contract).
            if (!(Float2.Distance(point, playerPos) >= MinDistanceFromPlayer))
                return false;
            foreach (FloatRect obstacle in chamber.Obstacles)
                if (obstacle.Expanded(SpawnClearance).Contains(point))
                    return false;
            // An obstacle containing the player position itself cannot
            // block their line of sight out of it. Physics never puts
            // the player inside an obstacle, but if it ever did,
            // spawning nothing would be worse than spawning fairly.
            foreach (FloatRect obstacle in chamber.Obstacles)
            {
                if (obstacle.Contains(playerPos))
                    continue;
                if (SegmentHitsRect(playerPos, point, obstacle))
                    return false;
            }
            return true;
        }

        private static bool SeparatedFromAll(
            Float2 point, List<Float2> chosen, float separation)
        {
            foreach (Float2 other in chosen)
                if (Float2.Distance(point, other) < separation)
                    return false;
            return true;
        }

        private static void Shuffle(List<Float2> points, ref SplitMix64 rng)
        {
            for (int i = points.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                Float2 swap = points[i];
                points[i] = points[j];
                points[j] = swap;
            }
        }

        // Slab-method segment/rect intersection, inclusive of edges.
        private static bool SegmentHitsRect(Float2 a, Float2 b, FloatRect rect)
        {
            float tMin = 0f;
            float tMax = 1f;
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            if (Math.Abs(dx) < 0.000001f)
            {
                if (a.X < rect.MinX || a.X > rect.MaxX)
                    return false;
            }
            else
            {
                float t1 = (rect.MinX - a.X) / dx;
                float t2 = (rect.MaxX - a.X) / dx;
                tMin = Math.Max(tMin, Math.Min(t1, t2));
                tMax = Math.Min(tMax, Math.Max(t1, t2));
            }
            if (Math.Abs(dy) < 0.000001f)
            {
                if (a.Y < rect.MinY || a.Y > rect.MaxY)
                    return false;
            }
            else
            {
                float t1 = (rect.MinY - a.Y) / dy;
                float t2 = (rect.MaxY - a.Y) / dy;
                tMin = Math.Max(tMin, Math.Min(t1, t2));
                tMax = Math.Min(tMax, Math.Max(t1, t2));
            }
            return tMax >= tMin;
        }
    }
}
