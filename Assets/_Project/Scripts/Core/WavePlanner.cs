using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>Pure spawn planning for enemy waves.</summary>
    public static class WavePlanner
    {
        /// <summary>
        /// Picks up to <paramref name="count"/> distinct spawn points from
        /// <paramref name="candidates"/> that are at least
        /// <paramref name="minDistance"/> away from <paramref name="playerPos"/>
        /// (exactly minDistance is allowed). Selection is a seeded shuffle, so
        /// the same seed and inputs always produce the same points in the same
        /// order. If fewer candidates are eligible than requested, only the
        /// eligible ones are returned: minDistance is never violated to fill
        /// the wave. Duplicate candidate positions are considered once.
        /// Candidates with NaN or infinite components are excluded. A NaN
        /// <paramref name="minDistance"/> is treated as +infinity (no point
        /// is far enough), so the result is empty rather than allowing a
        /// spawn glued to the player; a negative minDistance counts as 0.
        /// </summary>
        public static List<Float2> PickSpawnPoints(
            IReadOnlyList<Float2> candidates, Float2 playerPos, float minDistance, int count,
            ref SplitMix64 rng)
        {
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));

            var result = new List<Float2>();
            if (count <= 0)
                return result;
            if (float.IsNaN(minDistance))
                return result;

            float min = minDistance > 0f ? minDistance : 0f;
            float minDistanceSquared = min * min;

            var eligible = new List<Float2>();
            for (int i = 0; i < candidates.Count; i++)
            {
                Float2 candidate = candidates[i];
                if (float.IsNaN(candidate.X) || float.IsNaN(candidate.Y) ||
                    float.IsInfinity(candidate.X) || float.IsInfinity(candidate.Y))
                    continue;
                // Written as !(>=) so a NaN distance (e.g. NaN playerPos)
                // also excludes the candidate instead of slipping through.
                if (!((candidate - playerPos).LengthSquared >= minDistanceSquared))
                    continue;
                if (!eligible.Contains(candidate))
                    eligible.Add(candidate);
            }

            // Fisher-Yates shuffle driven by the seeded RNG.
            for (int i = eligible.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                Float2 swap = eligible[i];
                eligible[i] = eligible[j];
                eligible[j] = swap;
            }

            int take = count < eligible.Count ? count : eligible.Count;
            for (int i = 0; i < take; i++)
                result.Add(eligible[i]);
            return result;
        }
    }
}
