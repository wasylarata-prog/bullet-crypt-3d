using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class RingMapTests
    {
        private const float Tol = 0.0001f;

        // Structural signature only: Seed/SeedCode excluded on purpose, so
        // "different seeds, different rings" cannot pass trivially.
        private static string Signature(RingMap map)
        {
            var sb = new StringBuilder();
            foreach (RingChamber chamber in map.Chambers)
            {
                sb.Append('|').Append((int)chamber.Sector)
                    .Append(':').Append((int)chamber.Role)
                    .Append(':').Append(chamber.ObstacleTemplateIndex)
                    .Append(":[");
                foreach (RingWave wave in chamber.Waves)
                {
                    sb.Append('(');
                    foreach (RingSpawn spawn in wave.Spawns)
                        sb.Append(spawn.VariantId).Append(spawn.IsElite ? "!" : "").Append(',');
                    sb.Append(')');
                }
                sb.Append(']');
                sb.Append("extras:[");
                foreach (RingSpawn[] extras in chamber.ExtraCompanions)
                {
                    sb.Append('(');
                    foreach (RingSpawn spawn in extras)
                        sb.Append(spawn.VariantId).Append(',');
                    sb.Append(')');
                }
                sb.Append("]toll:[");
                foreach (RingSpawn spawn in chamber.TollSpawns)
                    sb.Append(spawn.VariantId).Append(',');
                sb.Append(']');
            }
            sb.Append("|secrets:");
            foreach (RingSecretSocket socket in map.SecretSockets)
                if (socket.IsChosen)
                    sb.Append(socket.Id).Append(':').Append((int)socket.Reward).Append(',');
            return sb.ToString();
        }

        // Door-to-door BFS over the public door list. Secret walls and the
        // center door can be excluded to prove the guarantees of B1/B9:
        // seals/services reachable without secrets, center only with
        // 3 seals, secrets optional.
        private static HashSet<int> ReachableAreas(
            RingMap map, int startAreaId, bool allowSecretWalls, bool allowCenterDoor)
        {
            var adjacency = new Dictionary<int, List<int>>();
            foreach (RingDoor door in map.Doors)
            {
                if (door.Kind == RingDoorKind.SecretWall && !allowSecretWalls)
                    continue;
                if (door.Kind == RingDoorKind.Center && !allowCenterDoor)
                    continue;
                AddEdge(adjacency, door.AreaA, door.AreaB);
                AddEdge(adjacency, door.AreaB, door.AreaA);
            }
            var visited = new HashSet<int>();
            var queue = new Queue<int>();
            visited.Add(startAreaId);
            queue.Enqueue(startAreaId);
            while (queue.Count > 0)
            {
                int area = queue.Dequeue();
                List<int> next;
                if (!adjacency.TryGetValue(area, out next))
                    continue;
                foreach (int other in next)
                    if (visited.Add(other))
                        queue.Enqueue(other);
            }
            return visited;
        }

        private static void AddEdge(Dictionary<int, List<int>> adjacency, int from, int to)
        {
            List<int> list;
            if (!adjacency.TryGetValue(from, out list))
            {
                list = new List<int>();
                adjacency[from] = list;
            }
            list.Add(to);
        }

        private static void AssertRect(
            float minX, float minY, float width, float height, FloatRect actual, string what)
        {
            Assert.AreEqual(minX, actual.MinX, Tol, what + " MinX");
            Assert.AreEqual(minY, actual.MinY, Tol, what + " MinY");
            Assert.AreEqual(width, actual.Width, Tol, what + " Width");
            Assert.AreEqual(height, actual.Height, Tol, what + " Height");
        }

        private static float DistancePointToRect(Float2 point, FloatRect rect)
        {
            float dx = Math.Max(Math.Max(rect.MinX - point.X, 0f), point.X - rect.MaxX);
            float dy = Math.Max(Math.Max(rect.MinY - point.Y, 0f), point.Y - rect.MaxY);
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        [Test]
        public void Generate_SameSeed_ProducesIdenticalRing()
        {
            RingMap a = RingMapGenerator.Generate(123456789UL);
            RingMap b = RingMapGenerator.Generate(123456789UL);
            Assert.AreEqual(Signature(a), Signature(b));
            Assert.AreEqual(a.SeedCode, b.SeedCode);
        }

        [Test]
        public void Generate_DifferentSeeds_ProduceDifferentRings()
        {
            var signatures = new HashSet<string>();
            for (ulong seed = 0; seed < 50; seed++)
                signatures.Add(Signature(RingMapGenerator.Generate(seed)));
            Assert.GreaterOrEqual(signatures.Count, 40,
                "50 seeds produced only " + signatures.Count + " distinct rings");
        }

        [Test]
        public void Generate_GeometryMatchesB1()
        {
            RingMap map = RingMapGenerator.Generate(42UL);

            // Center 16x9 at (-8,-4.5); annular corridor between the inner
            // (-11,-7.5)-(11,7.5) and outer (-17,-10.5)-(17,10.5) rects.
            AssertRect(-8f, -4.5f, 16f, 9f, map.CenterRect, "center");
            AssertRect(-11f, -7.5f, 22f, 15f, map.CorridorInnerRect, "corridor inner");
            AssertRect(-17f, -10.5f, 34f, 21f, map.CorridorOuterRect, "corridor outer");
            Assert.AreEqual(4, map.CorridorRects.Length);
            foreach (FloatRect corridor in map.CorridorRects)
            {
                Assert.IsTrue(corridor.MinX >= map.CorridorOuterRect.MinX - Tol);
                Assert.IsTrue(corridor.MaxX <= map.CorridorOuterRect.MaxX + Tol);
                Assert.IsTrue(corridor.MinY >= map.CorridorOuterRect.MinY - Tol);
                Assert.IsTrue(corridor.MaxY <= map.CorridorOuterRect.MaxY + Tol);
                Assert.IsFalse(corridor.Overlaps(map.CenterRect),
                    "Corridor rect overlaps the center chamber");
            }

            // Six 14x9 sector chambers: north/south rows, x bands
            // [-21,-7], [-7,7], [7,21]. Slot order clockwise from NW.
            float[,] expected =
            {
                { -21f, 10.5f }, { -7f, 10.5f }, { 7f, 10.5f },
                { 7f, -19.5f }, { -7f, -19.5f }, { -21f, -19.5f },
            };
            Assert.AreEqual(6, map.Chambers.Length);
            for (int i = 0; i < 6; i++)
            {
                RingChamber chamber = map.Chambers[i];
                Assert.AreEqual(i, chamber.Id);
                AssertRect(expected[i, 0], expected[i, 1], 14f, 9f,
                    chamber.Rect, "chamber " + i);

                // Door of 2.4 centered on the wall facing the corridor.
                RingDoor door = map.Doors[chamber.DoorId];
                Assert.AreEqual(RingDoorKind.Chamber, door.Kind);
                Assert.AreEqual(2.4f, door.Width, Tol, "door width chamber " + i);
                Assert.AreEqual(chamber.Rect.Center.X, door.Center.X, Tol,
                    "door not centered, chamber " + i);
                float corridorWallY = i < 3 ? 10.5f : -10.5f;
                Assert.AreEqual(corridorWallY, door.Center.Y, Tol,
                    "door not on corridor wall, chamber " + i);
            }

            // Central door to the south, x[-1.2,1.2]; entry in the south
            // corridor at (0,-9).
            RingDoor centerDoor = map.Doors[map.CenterDoorId];
            Assert.AreEqual(RingDoorKind.Center, centerDoor.Kind);
            Assert.AreEqual(2.4f, centerDoor.Width, Tol);
            Assert.AreEqual(0f, centerDoor.Center.X, Tol);
            Assert.AreEqual(-4.5f, centerDoor.Center.Y, Tol);
            Assert.AreEqual(3, centerDoor.RequiresSeals);
            Assert.AreEqual(0f, map.EntryPoint.X, Tol);
            Assert.AreEqual(-9f, map.EntryPoint.Y, Tol);
        }

        [Test]
        public void Generate_PackagesRotateTogether()
        {
            var forjaSlots = new HashSet<int>();
            for (ulong seed = 0; seed < 300; seed++)
            {
                RingMap map = RingMapGenerator.Generate(seed);
                var sectors = new HashSet<RingSector>();
                int seals = 0;
                foreach (RingChamber chamber in map.Chambers)
                {
                    Assert.IsTrue(sectors.Add(chamber.Sector),
                        "Sector repeats, seed " + seed);
                    // Sector+family+role package is never split.
                    switch (chamber.Sector)
                    {
                        case RingSector.Forja:
                        case RingSector.Catacumbas:
                        case RingSector.Archivo:
                            Assert.AreEqual(RingRole.Seal, chamber.Role,
                                chamber.Sector + " must guard a seal, seed " + seed);
                            seals++;
                            break;
                        case RingSector.Taller:
                            Assert.AreEqual(RingRole.Shop, chamber.Role);
                            break;
                        case RingSector.CriptaBaja:
                            Assert.AreEqual(RingRole.Chest, chamber.Role);
                            break;
                        case RingSector.JardinDeCeniza:
                            Assert.AreEqual(RingRole.Rest, chamber.Role);
                            break;
                        default:
                            Assert.Fail("Unknown sector " + chamber.Sector);
                            break;
                    }
                    if (chamber.Sector == RingSector.Forja)
                        forjaSlots.Add(chamber.Id);
                }
                Assert.AreEqual(3, seals, "seed " + seed);

                // Rotation preserves the alternating seal/service ring:
                // no two seal chambers are ever neighbours.
                for (int i = 0; i < 6; i++)
                {
                    bool here = map.Chambers[i].Role == RingRole.Seal;
                    bool next = map.Chambers[(i + 1) % 6].Role == RingRole.Seal;
                    Assert.AreNotEqual(here, next,
                        "Seal/service alternation broken at slot " + i + ", seed " + seed);
                }
            }
            Assert.AreEqual(6, forjaSlots.Count,
                "Forja only visited slots " + string.Join(",", forjaSlots) +
                " in 300 seeds; rotation is not reaching every slot");
        }

        [Test]
        public void SeedCode_IsV2AndRoundTrips()
        {
            var seeds = new List<ulong>
                { 0UL, 1UL, 2UL, ulong.MaxValue, 0xDEADBEEFCAFEBABEUL };
            var rng = new SplitMix64(20261212UL);
            for (int i = 0; i < 100; i++)
                seeds.Add(rng.NextUInt64());

            var codes = new HashSet<string>();
            foreach (ulong seed in seeds)
            {
                string code = RingMapGenerator.MakeSeedCode(seed);
                Assert.IsTrue(Regex.IsMatch(
                        code, "^v2-[0-9A-F][0-9ABCDEFGHJKMNPQRSTVWXYZ]{12}$"),
                    "Seed " + seed + " produced code '" + code + "'");
                Assert.IsTrue(codes.Add(code), "Code '" + code + "' repeats");
                ulong parsed;
                int version;
                Assert.IsTrue(RingMapGenerator.TryParseSeedCode(code, out parsed, out version),
                    "Own code '" + code + "' does not parse");
                Assert.AreEqual(seed, parsed);
                Assert.AreEqual(2, version);
                Assert.AreEqual(code, RingMapGenerator.Generate(seed).SeedCode);
                Assert.AreEqual(2, RingMapGenerator.Generate(seed).GeneratorVersion);
            }
        }

        [Test]
        public void TryParseSeedCode_RejectsV1AndInvalidCodes()
        {
            string valid = RingMapGenerator.MakeSeedCode(12345UL);
            string payload = valid.Substring(3);

            // A v1 code must not silently reproduce a 0.2 run as a ring;
            // the version is reported so the UI can warn.
            ulong seed;
            int version;
            Assert.IsFalse(RingMapGenerator.TryParseSeedCode(
                "v1-" + payload, out seed, out version));
            Assert.AreEqual(1, version);

            string[] invalid =
            {
                null, "", "   ", "v2", "v2-", "v2-" + payload.Substring(1),
                "v2-" + payload + "0", payload, "2-" + payload, "x2-" + payload,
                "v02-" + payload, "v2_" + payload,
                "v2-" + payload.Substring(0, 12) + "I",
                "v2-" + payload.Substring(0, 12) + "O",
                "v2-G" + payload.Substring(1), // first char beyond 4 bits
            };
            foreach (string code in invalid)
            {
                Assert.IsFalse(RingMapGenerator.TryParseSeedCode(code, out seed, out version),
                    "Invalid code '" + (code ?? "<null>") + "' parsed as seed " + seed);
            }

            Assert.IsTrue(RingMapGenerator.TryParseSeedCode(
                "  " + valid.ToLowerInvariant() + " ", out seed, out version));
            Assert.AreEqual(12345UL, seed);
            Assert.AreEqual(2, version);
        }

        [Test]
        public void Generate_ExtremeSeeds_AreValid()
        {
            foreach (ulong seed in new[] { 0UL, 1UL, ulong.MaxValue, 0xDEADBEEFCAFEBABEUL })
            {
                string error;
                Assert.IsTrue(RingMapGenerator.Validate(
                        RingMapGenerator.Generate(seed), out error),
                    "Seed " + seed + " invalid: " + error);
            }
        }

        [Test]
        public void SeedSweep_500Seeds_AllDesignGuaranteesHold()
        {
            var signatures = new HashSet<string>();
            var chosenPerSocket = new int[6];
            var rewardCounts = new Dictionary<RingSecretReward, int>();
            for (ulong seed = 0; seed < 500; seed++)
            {
                RingMap map = RingMapGenerator.Generate(seed);
                string error;
                Assert.IsTrue(RingMapGenerator.Validate(map, out error),
                    "Seed " + seed + " invalid: " + error);
                signatures.Add(Signature(map));

                int start = map.EntryAreaId;

                // Without secrets and without seals: every chamber (all
                // seals and services) and every corridor segment is
                // reachable; the center and the secret alcoves are not.
                HashSet<int> locked = ReachableAreas(map, start, false, false);
                foreach (RingChamber chamber in map.Chambers)
                    Assert.IsTrue(locked.Contains(chamber.AreaId),
                        "Chamber " + chamber.Id + " (" + chamber.Sector +
                        ") unreachable without secrets, seed " + seed);
                foreach (RingArea area in map.Areas)
                {
                    if (area.Kind == RingAreaKind.Corridor)
                        Assert.IsTrue(locked.Contains(area.Id),
                            "Corridor segment " + area.Id + " unreachable, seed " + seed);
                    if (area.Kind == RingAreaKind.Secret)
                        Assert.IsFalse(locked.Contains(area.Id),
                            "Secret reachable without breaking its wall, seed " + seed);
                }
                Assert.IsFalse(locked.Contains(map.CenterAreaId),
                    "Center reachable without 3 seals, seed " + seed);

                // With the center door open the boss chamber is reachable,
                // still without touching any secret.
                HashSet<int> open = ReachableAreas(map, start, false, true);
                Assert.IsTrue(open.Contains(map.CenterAreaId),
                    "Center unreachable with 3 seals, seed " + seed);
                foreach (RingArea area in map.Areas)
                    if (area.Kind == RingAreaKind.Secret)
                        Assert.IsFalse(open.Contains(area.Id),
                            "Secret on the obligatory path, seed " + seed);

                // Secrets: exactly 3 of 6 sockets, alcoves 5x4 behind the
                // exterior wall, no overlap with anything, each a leaf
                // (degree 1) so it can never be a shortcut or a gate.
                Assert.AreEqual(6, map.SecretSockets.Length);
                Assert.AreEqual(3, map.Secrets.Length);
                var chosenChambers = new HashSet<int>();
                foreach (RingSecretSocket socket in map.Secrets)
                {
                    Assert.IsTrue(socket.IsChosen);
                    chosenPerSocket[socket.Id]++;
                    int rewardSeen;
                    rewardCounts.TryGetValue(socket.Reward, out rewardSeen);
                    rewardCounts[socket.Reward] = rewardSeen + 1;
                    Assert.IsTrue(chosenChambers.Add(socket.ChamberId),
                        "Two secrets behind one chamber, seed " + seed);
                    AssertRect(socket.AlcoveRect.MinX, socket.AlcoveRect.MinY, 5f, 4f,
                        socket.AlcoveRect, "alcove");
                    RingChamber host = map.Chambers[socket.ChamberId];
                    bool north = host.Rect.MinY > 0f;
                    float exteriorY = north ? host.Rect.MaxY : host.Rect.MinY;
                    Assert.AreEqual(north ? exteriorY : exteriorY - 4f,
                        socket.AlcoveRect.MinY, Tol,
                        "Alcove not behind exterior wall, seed " + seed);
                    foreach (RingChamber other in map.Chambers)
                        Assert.IsFalse(socket.AlcoveRect.Overlaps(other.Rect),
                            "Alcove overlaps a chamber, seed " + seed);
                    Assert.IsFalse(socket.AlcoveRect.Overlaps(map.CorridorOuterRect),
                        "Alcove overlaps the corridor, seed " + seed);
                    foreach (RingSecretSocket other in map.Secrets)
                        if (other.Id != socket.Id)
                            Assert.IsFalse(socket.AlcoveRect.Overlaps(other.AlcoveRect),
                                "Alcoves overlap, seed " + seed);

                    int degree = 0;
                    foreach (RingDoor door in map.Doors)
                        if (door.AreaA == socket.AreaId || door.AreaB == socket.AreaId)
                            degree++;
                    Assert.AreEqual(1, degree,
                        "Secret alcove is not a leaf, seed " + seed);
                }

                // Hybrid composition, entry safety, obstacle clearances.
                foreach (RingChamber chamber in map.Chambers)
                {
                    Assert.IsFalse(chamber.Rect.Contains(map.EntryPoint),
                        "Entry inside a chamber, seed " + seed);
                    if (chamber.Role == RingRole.Seal)
                        Assert.AreEqual(2, chamber.Waves.Length,
                            "Seal chamber must have 2 waves, seed " + seed);
                    else
                        Assert.IsTrue(chamber.Waves.Length >= 1 &&
                                      chamber.Waves.Length <= 2,
                            "Service chamber must have 1-2 waves, seed " + seed);

                    int elites = 0;
                    foreach (RingWave wave in chamber.Waves)
                    {
                        var patterns = new HashSet<EnemyPattern>();
                        foreach (RingSpawn spawn in wave.Spawns)
                        {
                            patterns.Add(spawn.Pattern);
                            RingVariant variant = RingVariants.Find(spawn.VariantId);
                            Assert.IsNotNull(variant,
                                "Unknown variant '" + spawn.VariantId + "'");
                            Assert.AreEqual(chamber.Sector, variant.Sector,
                                "Variant family does not match sector, seed " + seed);
                            Assert.AreEqual(spawn.Pattern, variant.Pattern);
                            if (spawn.IsElite)
                                elites++;
                        }
                        Assert.GreaterOrEqual(patterns.Count, 2,
                            "Wave is not hybrid in chamber " + chamber.Id +
                            ", seed " + seed);
                    }
                    if (chamber.Role == RingRole.Seal)
                    {
                        Assert.AreEqual(1, elites,
                            "Seal chamber needs exactly 1 elite, seed " + seed);
                        int lastWaveElites = 0;
                        foreach (RingSpawn spawn in chamber.Waves[1].Spawns)
                            if (spawn.IsElite)
                                lastWaveElites++;
                        Assert.AreEqual(1, lastWaveElites,
                            "Seal elite must be in the second wave, seed " + seed);
                    }

                    foreach (Float2 spawnPoint in chamber.SpawnPoints)
                    {
                        Assert.IsTrue(chamber.Rect.Contains(spawnPoint),
                            "Spawn outside chamber, seed " + seed);
                        Assert.GreaterOrEqual(
                            Float2.Distance(spawnPoint, map.EntryPoint), 4f,
                            "Spawn too close to entry, seed " + seed);
                        foreach (FloatRect obstacle in chamber.Obstacles)
                            Assert.IsFalse(obstacle.Expanded(0.35f).Contains(spawnPoint),
                                "Spawn inside obstacle, seed " + seed);
                    }
                    RingDoor door = map.Doors[chamber.DoorId];
                    foreach (FloatRect obstacle in chamber.Obstacles)
                    {
                        Assert.IsTrue(obstacle.MinX >= chamber.Rect.MinX - Tol &&
                                      obstacle.MaxX <= chamber.Rect.MaxX + Tol &&
                                      obstacle.MinY >= chamber.Rect.MinY - Tol &&
                                      obstacle.MaxY <= chamber.Rect.MaxY + Tol,
                            "Obstacle escapes chamber, seed " + seed);
                        Assert.GreaterOrEqual(
                            DistancePointToRect(door.Center, obstacle), 1.2f,
                            "Obstacle blocks the door, seed " + seed);
                        Assert.GreaterOrEqual(
                            DistancePointToRect(chamber.InteractablePoint, obstacle), 1f,
                            "Obstacle blocks the interactable, seed " + seed);
                    }
                }
            }
            Assert.GreaterOrEqual(signatures.Count, 400,
                "500 seeds produced only " + signatures.Count + " distinct rings");

            // Secret distribution: every socket is chosen a fair share of
            // the time (expected 250 of 500; the band is far wider than
            // the binomial spread) and every reward type actually appears.
            for (int socket = 0; socket < 6; socket++)
                Assert.IsTrue(chosenPerSocket[socket] >= 150 &&
                              chosenPerSocket[socket] <= 350,
                    "Socket " + socket + " chosen " + chosenPerSocket[socket] +
                    " times in 500 seeds");
            foreach (RingSecretReward reward in
                     Enum.GetValues(typeof(RingSecretReward)))
            {
                int seen;
                rewardCounts.TryGetValue(reward, out seen);
                Assert.GreaterOrEqual(seen, 150,
                    "Secret reward " + reward + " appeared only " + seen +
                    " times among 1500 chosen secrets");
            }
        }

        [Test]
        public void VariantCatalog_HasOneVariantPerSectorAndPattern()
        {
            Assert.AreEqual(48, RingVariants.All.Count);
            var ids = new HashSet<string>();
            int hotZones = 0;
            foreach (RingVariant variant in RingVariants.All)
            {
                Assert.IsTrue(ids.Add(variant.Id), "Duplicate variant " + variant.Id);
                Assert.AreEqual(variant.Id,
                    RingVariants.IdFor(variant.Sector, variant.Pattern));
                Assert.AreSame(variant, RingVariants.Find(variant.Id));
                if (variant.LeavesHotZone)
                {
                    hotZones++;
                    // B7: the single new behaviour is the Forja hybrid's
                    // brief hot zone on death.
                    Assert.AreEqual(RingSector.Forja, variant.Sector);
                    Assert.AreEqual(EnemyPattern.Chaser, variant.Pattern);
                }
            }
            Assert.AreEqual(1, hotZones);
            Assert.IsNull(RingVariants.Find("no-existe"));
            Assert.IsNull(RingVariants.Find(null));
        }

        [Test]
        public void ScalingTier_FollowsSealsObtained()
        {
            Assert.AreEqual(0, RingMapGenerator.ScalingTier(0));
            Assert.AreEqual(1, RingMapGenerator.ScalingTier(1));
            Assert.AreEqual(2, RingMapGenerator.ScalingTier(2));
            Assert.AreEqual(2, RingMapGenerator.ScalingTier(3));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RingMapGenerator.ScalingTier(-1));
        }

        [Test]
        public void TryGetAreaAt_FindsChamberCenterAndCorridor()
        {
            RingMap map = RingMapGenerator.Generate(7UL);
            int areaId;
            Assert.IsTrue(map.TryGetAreaAt(map.EntryPoint, out areaId));
            Assert.AreEqual(map.EntryAreaId, areaId);
            Assert.IsTrue(map.TryGetAreaAt(new Float2(0f, 0f), out areaId));
            Assert.AreEqual(map.CenterAreaId, areaId);
            foreach (RingChamber chamber in map.Chambers)
            {
                Assert.IsTrue(map.TryGetAreaAt(chamber.Rect.Center, out areaId));
                Assert.AreEqual(chamber.AreaId, areaId);
            }
            Assert.IsFalse(map.TryGetAreaAt(new Float2(100f, 100f), out areaId));
            Assert.AreEqual(-1, areaId);
        }

        // B-1: the passage through the inner block is corridor, never the
        // center. If it counted as center, boss activation could fire
        // with the player south of the gate segment and softlock the run.
        [Test]
        public void TryGetAreaAt_PassageIsCorridorAndVoidIsOutside()
        {
            RingMap map = RingMapGenerator.Generate(7UL);
            int areaId;

            // Passage points (x in [-1.2,1.2], y in [-7.5,-4.5]) belong
            // to the south corridor area.
            foreach (Float2 point in new[]
                     {
                         new Float2(0f, -6f), new Float2(0f, -7.4f),
                         new Float2(1.1f, -5f), new Float2(-1.1f, -7.5f),
                     })
            {
                Assert.IsTrue(map.TryGetAreaAt(point, out areaId),
                    "Passage point " + point + " has no area");
                Assert.AreEqual(map.EntryAreaId, areaId,
                    "Passage point " + point + " must be corridor, not center");
            }

            // Just north of the door segment is the center; the segment
            // itself resolves to the center by precedence (activation
            // still refuses it: too close to the door).
            Assert.IsTrue(map.TryGetAreaAt(new Float2(0f, -4.4f), out areaId));
            Assert.AreEqual(map.CenterAreaId, areaId);
            Assert.IsTrue(map.TryGetAreaAt(new Float2(0f, -4.5f), out areaId));
            Assert.AreEqual(map.CenterAreaId, areaId);

            // The solid inner block around the center is void, as is an
            // unchosen alcove and any NaN point.
            foreach (Float2 point in new[]
                     {
                         new Float2(0f, 6f), new Float2(-10f, 0f),
                         new Float2(10f, 0f), new Float2(5f, -6f),
                         new Float2(float.NaN, 0f),
                     })
            {
                Assert.IsFalse(map.TryGetAreaAt(point, out areaId),
                    "Void point " + point + " resolved to area " + areaId);
                Assert.AreEqual(-1, areaId);
            }
            foreach (RingSecretSocket socket in map.SecretSockets)
            {
                bool found = map.TryGetAreaAt(socket.AlcoveRect.Center, out areaId);
                if (socket.IsChosen)
                {
                    Assert.IsTrue(found);
                    Assert.AreEqual(socket.AreaId, areaId);
                }
                else
                {
                    Assert.IsFalse(found,
                        "Unchosen alcove " + socket.Id + " must be void");
                }
            }

            // Shared chamber/corridor edge resolves to the chamber.
            RingChamber north = map.Chambers[1];
            Assert.IsTrue(map.TryGetAreaAt(
                new Float2(north.Rect.Center.X, 10.5f), out areaId));
            Assert.AreEqual(north.AreaId, areaId);
        }

        // B4 activation: fully inside (whole player disc) and clear of
        // the door segment, so closing gates can never trap the player
        // outside or clip them in the doorway.
        [Test]
        public void Activation_RequiresFullyInsideAndClearOfDoor()
        {
            RingMap map = RingMapGenerator.Generate(7UL);
            RingChamber chamber = map.Chambers[0]; // NW: x[-21,-7], y[10.5,19.5], door (-14,10.5)
            float clearance = RingActivation.DoorClearance;

            Assert.IsFalse(map.CanActivateChamber(
                chamber.Id, new Float2(-14f, 10.9f)),
                "Just inside the doorway must not activate");
            Assert.IsFalse(map.CanActivateChamber(
                chamber.Id, new Float2(-14f, 10.5f + clearance - 0.01f)));
            Assert.IsTrue(map.CanActivateChamber(
                chamber.Id, new Float2(-14f, 10.5f + clearance)),
                "Exactly at the clearance distance activates");
            Assert.IsTrue(map.CanActivateChamber(
                chamber.Id, chamber.Rect.Center));
            // Disc crossing the side wall: not fully inside.
            Assert.IsFalse(map.CanActivateChamber(
                chamber.Id, new Float2(-20.8f, 15f)));
            Assert.IsTrue(map.CanActivateChamber(
                chamber.Id, new Float2(-20.65f, 15f)),
                "Disc exactly touching the wall is fully inside");
            Assert.IsFalse(map.CanActivateChamber(
                chamber.Id, new Float2(-14f, 9f)), "Corridor never activates");
            Assert.IsFalse(map.CanActivateChamber(
                chamber.Id, new Float2(float.NaN, 15f)));
            Assert.IsFalse(map.CanActivateChamber(
                chamber.Id, chamber.Rect.Center, 100f),
                "A disc larger than the chamber is never fully inside");
            Assert.Throws<ArgumentException>(
                () => map.CanActivateChamber(99, chamber.Rect.Center));

            // Boss: only fully inside CenterRect and clear of the center
            // door; the passage can never activate it (no softlock).
            Assert.IsFalse(map.CanActivateBoss(new Float2(0f, -6f)),
                "Passage must never activate the boss");
            Assert.IsFalse(map.CanActivateBoss(new Float2(0f, -4.4f)));
            Assert.IsFalse(map.CanActivateBoss(
                new Float2(0f, -4.5f + clearance - 0.01f)));
            Assert.IsTrue(map.CanActivateBoss(
                new Float2(0f, -4.5f + clearance)));
            Assert.IsTrue(map.CanActivateBoss(new Float2(0f, 0f)));
            Assert.IsFalse(map.CanActivateBoss(new Float2(7.8f, 0f)),
                "Disc crossing the center wall is not fully inside");
            Assert.IsTrue(map.CanActivateBoss(new Float2(7.65f, 0f)));
        }

        // B-2: extra companions per seal tier are applied in Core, with
        // the validated arena ceiling of 4 simultaneous enemies; overflow
        // becomes sequential sub-waves, never a bigger simultaneous wave.
        [Test]
        public void EffectiveWaves_ApplyExtrasWithSimultaneousCeiling()
        {
            Assert.AreEqual(4, RingMapGenerator.MaxSimultaneousPerWave);
            for (ulong seed = 0; seed < 100; seed++)
            {
                RingMap map = RingMapGenerator.Generate(seed);
                foreach (RingChamber chamber in map.Chambers)
                {
                    int baseTotal = 0;
                    int baseElites = 0;
                    foreach (RingWave wave in chamber.Waves)
                    {
                        Assert.LessOrEqual(wave.Spawns.Count,
                            RingMapGenerator.MaxSimultaneousPerWave,
                            "Base wave above the arena ceiling, seed " + seed);
                        baseTotal += wave.Spawns.Count;
                        foreach (RingSpawn spawn in wave.Spawns)
                            if (spawn.IsElite)
                                baseElites++;
                    }
                    for (int seals = 0; seals <= 3; seals++)
                    {
                        int tier = RingMapGenerator.ExtraCompanionsForSeals(seals);
                        RingWave[] effective =
                            RingMapGenerator.EffectiveWaves(chamber, seals);
                        int total = 0;
                        int elites = 0;
                        foreach (RingWave wave in effective)
                        {
                            Assert.IsTrue(wave.Spawns.Count >= 1 &&
                                          wave.Spawns.Count <=
                                          RingMapGenerator.MaxSimultaneousPerWave,
                                "Effective wave of " + wave.Spawns.Count +
                                " breaks the ceiling, seed " + seed);
                            var patterns = new HashSet<EnemyPattern>();
                            foreach (RingSpawn spawn in wave.Spawns)
                            {
                                patterns.Add(spawn.Pattern);
                                if (spawn.IsElite)
                                    elites++;
                            }
                            Assert.GreaterOrEqual(patterns.Count, 2,
                                "Effective sub-wave is not hybrid, seed " + seed);
                            total += wave.Spawns.Count;
                        }
                        Assert.AreEqual(
                            baseTotal + tier * chamber.Waves.Length, total,
                            "Extras lost or duplicated, seed " + seed);
                        Assert.AreEqual(baseElites, elites,
                            "Elite count changed by extras, seed " + seed);
                    }
                }
            }
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RingMapGenerator.EffectiveWaves(
                    RingMapGenerator.Generate(1UL).Chambers[0], -1));
        }

        private static Float2 LocalPoint(RingChamber chamber, float u, float v)
        {
            bool north = chamber.Rect.MinY > 0f;
            return new Float2(
                chamber.Rect.MinX + u,
                north ? chamber.Rect.MinY + v : chamber.Rect.MaxY - v);
        }

        // Independent segment/rect intersection for LOS assertions.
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

        private static void AssertSpawnSet(
            RingMap map, RingChamber chamber, Float2 player, List<Float2> points)
        {
            Assert.AreEqual(4, points.Count,
                "Full wave does not fit with player at " + player +
                " in chamber " + chamber.Id);
            RingDoor door = map.Doors[chamber.DoorId];
            for (int i = 0; i < points.Count; i++)
            {
                Assert.GreaterOrEqual(
                    RingActivation.DistanceToSegment(
                        points[i], door.SegmentA, door.SegmentB),
                    RingSpawnPlanner.MinDistanceFromDoor - 0.0001f,
                    "Spawn " + points[i] + " blocks the chamber door");
                Assert.GreaterOrEqual(
                    Float2.Distance(points[i], player),
                    RingSpawnPlanner.MinDistanceFromPlayer - 0.0001f,
                    "Spawn too close to player at " + player);
                Assert.IsTrue(
                    points[i].X >= chamber.Rect.MinX + 0.4f &&
                    points[i].X <= chamber.Rect.MaxX - 0.4f &&
                    points[i].Y >= chamber.Rect.MinY + 0.4f &&
                    points[i].Y <= chamber.Rect.MaxY - 0.4f,
                    "Spawn " + points[i] + " not inside chamber with margin");
                foreach (FloatRect obstacle in chamber.Obstacles)
                {
                    Assert.IsFalse(obstacle.Expanded(0.4f).Contains(points[i]),
                        "Spawn inside obstacle clearance");
                    // A grid position inside an obstacle is physically
                    // impossible; that obstacle cannot block sight out
                    // of itself (planner contract).
                    if (!obstacle.Contains(player))
                        Assert.IsFalse(
                            SegmentHitsRect(player, points[i], obstacle),
                            "Spawn without line of sight from " + player);
                }
                for (int j = i + 1; j < points.Count; j++)
                    Assert.GreaterOrEqual(
                        Float2.Distance(points[i], points[j]),
                        RingSpawnPlanner.MinSeparation - 0.0001f,
                        "Spawns stacked on each other");
            }
        }

        // B-2: a full wave (4) always fits at distance >= 4 with line of
        // sight, wherever the player stands, for every obstacle template.
        [Test]
        public void SpawnPlanner_FullWaveFitsAdversePlayerPositions()
        {
            var templateChambers = new Dictionary<int, KeyValuePair<RingMap, RingChamber>>();
            for (ulong seed = 0; seed < 200 && templateChambers.Count < 4; seed++)
            {
                RingMap map = RingMapGenerator.Generate(seed);
                foreach (RingChamber chamber in map.Chambers)
                    if (!templateChambers.ContainsKey(chamber.ObstacleTemplateIndex))
                        templateChambers[chamber.ObstacleTemplateIndex] =
                            new KeyValuePair<RingMap, RingChamber>(map, chamber);
            }
            Assert.AreEqual(4, templateChambers.Count,
                "Not every obstacle template was exercised");

            foreach (KeyValuePair<RingMap, RingChamber> pair in templateChambers.Values)
            {
                RingMap map = pair.Key;
                RingChamber chamber = pair.Value;
                Assert.GreaterOrEqual(chamber.SpawnPoints.Length, 12,
                    "Perimeter spawn candidates are too few");
                for (float u = 0.5f; u <= 13.5f; u += 1.3f)
                {
                    for (float v = 0.5f; v <= 8.5f; v += 1.3f)
                    {
                        Float2 player = LocalPoint(chamber, u, v);
                        // Adverse means physically possible: the player
                        // disc (radius 0.35) never intersects an obstacle.
                        bool possible = true;
                        foreach (FloatRect obstacle in chamber.Obstacles)
                            if (DistancePointToRect(player, obstacle) < 0.35f)
                                possible = false;
                        if (!possible)
                            continue;
                        var rng = new SplitMix64(999UL);
                        List<Float2> points = RingSpawnPlanner.PickSpawnPoints(
                            map, chamber.Id, player, 4, ref rng);
                        AssertSpawnSet(map, chamber, player, points);
                    }
                }
            }

            // Named adverse spots in every chamber of one map: center,
            // doorway, back center and the old candidate dead zone.
            RingMap anyMap = RingMapGenerator.Generate(42UL);
            foreach (RingChamber chamber in anyMap.Chambers)
            {
                foreach (Float2 local in new[]
                         {
                             new Float2(7f, 4.5f), new Float2(7f, 0.6f),
                             new Float2(7f, 8.2f), new Float2(4f, 5.2f),
                             new Float2(0.6f, 0.6f), new Float2(13.4f, 8.4f),
                         })
                {
                    Float2 player = LocalPoint(chamber, local.X, local.Y);
                    var rng = new SplitMix64(1234UL);
                    List<Float2> points = RingSpawnPlanner.PickSpawnPoints(
                        anyMap, chamber.Id, player, 4, ref rng);
                    AssertSpawnSet(anyMap, chamber, player, points);
                }
            }
        }

        [Test]
        public void SpawnPlanner_IsDeterministicAndRejectsOverCeiling()
        {
            RingMap map = RingMapGenerator.Generate(42UL);
            RingChamber chamber = map.Chambers[0];
            Float2 player = chamber.Rect.Center;
            var rngA = new SplitMix64(77UL);
            var rngB = new SplitMix64(77UL);
            List<Float2> a = RingSpawnPlanner.PickSpawnPoints(
                map, chamber.Id, player, 4, ref rngA);
            List<Float2> b = RingSpawnPlanner.PickSpawnPoints(
                map, chamber.Id, player, 4, ref rngB);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
                Assert.AreEqual(a[i], b[i]);

            var rng = new SplitMix64(1UL);
            Assert.AreEqual(0, RingSpawnPlanner.PickSpawnPoints(
                map, chamber.Id, player, 0, ref rng).Count);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                var r = new SplitMix64(1UL);
                RingSpawnPlanner.PickSpawnPoints(map, chamber.Id, player, 5, ref r);
            });
            Assert.Throws<ArgumentException>(() =>
            {
                var r = new SplitMix64(1UL);
                RingSpawnPlanner.PickSpawnPoints(map, 99, player, 1, ref r);
            });
            // Non-finite player positions are a caller bug, not an
            // empty wave: reject them instead of spawning nothing.
            foreach (Float2 bad in new[]
                     {
                         new Float2(float.NaN, player.Y),
                         new Float2(player.X, float.PositiveInfinity),
                         new Float2(float.NegativeInfinity, player.Y),
                     })
            {
                Assert.Throws<ArgumentException>(() =>
                {
                    var r = new SplitMix64(1UL);
                    RingSpawnPlanner.PickSpawnPoints(
                        map, chamber.Id, bad, 1, ref r);
                });
            }
        }

        // I-1: the grid fallback obeys MinDistanceFromDoor too, not
        // just the perimeter candidates. A synthetic shallow chamber
        // with no candidates forces the fallback, whose farthest-point
        // fill would otherwise pick the front-center grid point right
        // in front of the door segment.
        [Test]
        public void SpawnPlanner_GridFallbackKeepsDoorDistance()
        {
            RingMap map = RingMapGenerator.Generate(42UL);
            RingChamber chamber = map.Chambers[0]; // NW, door on south wall
            chamber.Rect = new FloatRect(
                chamber.Rect.MinX, chamber.Rect.MinY, 14f, 5f);
            chamber.SpawnPoints = new Float2[0];
            chamber.Obstacles = new FloatRect[0];
            Float2 player = new Float2(
                chamber.Rect.Center.X, chamber.Rect.MinY + 4.5f);
            var rng = new SplitMix64(5UL);
            List<Float2> points = RingSpawnPlanner.PickSpawnPoints(
                map, chamber.Id, player, 4, ref rng);
            Assert.AreEqual(4, points.Count,
                "Full wave must still fit in the shallow chamber");
            RingDoor door = map.Doors[chamber.DoorId];
            foreach (Float2 point in points)
                Assert.GreaterOrEqual(
                    RingActivation.DistanceToSegment(
                        point, door.SegmentA, door.SegmentB),
                    RingSpawnPlanner.MinDistanceFromDoor - 0.0001f,
                    "Grid spawn " + point + " blocks the chamber door");
        }

        // Minor: a malformed composition is an ArgumentException from
        // EffectiveWaves, never a NullReference/IndexOutOfRange crash.
        [Test]
        public void EffectiveWaves_MalformedChamberThrowsArgumentException()
        {
            RingMap map = RingMapGenerator.Generate(42UL);
            RingChamber chamber = map.Chambers[0];
            RingWave wave = chamber.Waves[0];
            chamber.Waves[0] = null;
            Assert.Throws<ArgumentException>(
                () => RingMapGenerator.EffectiveWaves(chamber, 0));
            chamber.Waves[0] = wave;

            RingSpawn[] extras = chamber.ExtraCompanions[0];
            chamber.ExtraCompanions[0] = null;
            Assert.Throws<ArgumentException>(
                () => RingMapGenerator.EffectiveWaves(chamber, 2));
            chamber.ExtraCompanions[0] = new[] { extras[0] };
            Assert.Throws<ArgumentException>(
                () => RingMapGenerator.EffectiveWaves(chamber, 2));
            chamber.ExtraCompanions[0] = extras;

            var spawns = new List<RingSpawn>(wave.Spawns);
            spawns[0] = null;
            chamber.Waves[0] = new RingWave(spawns);
            Assert.Throws<ArgumentException>(
                () => RingMapGenerator.EffectiveWaves(chamber, 0));
        }

        // Important 3: toll hybrid composition (sub-seed 105) and secret
        // reward type (sub-seed 106) are deterministic Core data.
        [Test]
        public void TollCompositionAndSecretReward_AreDeterministic()
        {
            Assert.AreEqual(105, RingMapGenerator.PurposeRingTolls);
            Assert.AreEqual(106, RingMapGenerator.PurposeRingSecretRewards);
            RingMap a = RingMapGenerator.Generate(31337UL);
            RingMap b = RingMapGenerator.Generate(31337UL);
            Assert.AreEqual(Signature(a), Signature(b));

            var tollSignatures = new HashSet<string>();
            for (ulong seed = 0; seed < 50; seed++)
            {
                RingMap map = RingMapGenerator.Generate(seed);
                var sb = new StringBuilder();
                foreach (RingChamber chamber in map.Chambers)
                {
                    Assert.AreEqual(2, chamber.TollSpawns.Length,
                        "Toll composition must hold the 2-hybrid ceiling");
                    Assert.AreNotEqual(
                        chamber.TollSpawns[0].Pattern,
                        chamber.TollSpawns[1].Pattern,
                        "Two toll hybrids must mix patterns");
                    foreach (RingSpawn spawn in chamber.TollSpawns)
                    {
                        Assert.IsFalse(spawn.IsElite, "Toll hybrids are never elite");
                        RingVariant variant = RingVariants.Find(spawn.VariantId);
                        Assert.IsNotNull(variant);
                        Assert.AreEqual(chamber.Sector, variant.Sector);
                        sb.Append(spawn.VariantId).Append(',');
                    }
                }
                tollSignatures.Add(sb.ToString());
                foreach (RingSecretSocket socket in map.Secrets)
                    Assert.IsTrue(Enum.IsDefined(
                        typeof(RingSecretReward), socket.Reward));
            }
            Assert.GreaterOrEqual(tollSignatures.Count, 40,
                "Toll composition barely varies by seed");
        }

        [Test]
        public void WorldBounds_ContainsWholeRing()
        {
            RingMap map = RingMapGenerator.Generate(42UL);
            AssertRect(-21f, -23.5f, 42f, 47f, map.WorldBounds, "world bounds");
            foreach (RingArea area in map.Areas)
            {
                Assert.IsTrue(area.Rect.MinX >= map.WorldBounds.MinX - Tol &&
                              area.Rect.MaxX <= map.WorldBounds.MaxX + Tol &&
                              area.Rect.MinY >= map.WorldBounds.MinY - Tol &&
                              area.Rect.MaxY <= map.WorldBounds.MaxY + Tol,
                    "Area " + area.Id + " escapes the world bounds");
            }
            foreach (RingSecretSocket socket in map.SecretSockets)
                Assert.IsTrue(socket.AlcoveRect.MinY >= map.WorldBounds.MinY - Tol &&
                              socket.AlcoveRect.MaxY <= map.WorldBounds.MaxY + Tol);
        }

        // Important 1: Validate is a real geometric check. Each mutation
        // breaks one guarantee and must be rejected, never throw.
        [Test]
        public void Validate_RejectsMutatedMaps()
        {
            AssertValid(RingMapGenerator.Generate(42UL));

            // Door segment off the shared chamber/corridor edge.
            RingMap map = RingMapGenerator.Generate(42UL);
            RingDoor door = map.Doors[map.Chambers[0].DoorId];
            door.SegmentA = new Float2(door.SegmentA.X, door.SegmentA.Y + 1f);
            door.SegmentB = new Float2(door.SegmentB.X, door.SegmentB.Y + 1f);
            AssertInvalid(map, "door off shared edge");

            // Door adjacency pointing at the wrong corridor segment.
            map = RingMapGenerator.Generate(42UL);
            door = map.Doors[map.Chambers[0].DoorId];
            door.AreaB = map.EntryAreaId; // north chamber, south corridor
            AssertInvalid(map, "door adjacency");

            // Alcove detached from its host chamber wall.
            map = RingMapGenerator.Generate(42UL);
            RingSecretSocket secret = map.Secrets[0];
            secret.AlcoveRect = new FloatRect(
                secret.AlcoveRect.MinX + 3f, secret.AlcoveRect.MinY, 5f, 4f);
            AssertInvalid(map, "alcove detached from host");

            // Interactable outside its chamber.
            map = RingMapGenerator.Generate(42UL);
            map.Chambers[0].InteractablePoint = new Float2(0f, 0f);
            AssertInvalid(map, "interactable outside chamber");

            // Spawn candidate glued to the door.
            map = RingMapGenerator.Generate(42UL);
            RingChamber chamber = map.Chambers[0];
            chamber.SpawnPoints[0] = map.Doors[chamber.DoorId].Center;
            AssertInvalid(map, "spawn at the door");

            // Wave above the simultaneous ceiling.
            map = RingMapGenerator.Generate(42UL);
            chamber = map.Chambers[0];
            var five = new List<RingSpawn>(chamber.Waves[0].Spawns);
            while (five.Count < 5)
                five.Add(new RingSpawn(
                    EnemyPattern.Fan,
                    RingVariants.IdFor(chamber.Sector, EnemyPattern.Fan), false));
            chamber.Waves[0] = new RingWave(five);
            AssertInvalid(map, "wave of five");

            // Elite inside the shop chamber.
            map = RingMapGenerator.Generate(42UL);
            foreach (RingChamber candidate in map.Chambers)
            {
                if (candidate.Role != RingRole.Shop)
                    continue;
                var spawns = new List<RingSpawn>(candidate.Waves[0].Spawns);
                spawns[0] = new RingSpawn(
                    spawns[0].Pattern, spawns[0].VariantId, true);
                candidate.Waves[0] = new RingWave(spawns);
            }
            AssertInvalid(map, "elite in shop");

            // Chest chamber without its guarding elite.
            map = RingMapGenerator.Generate(42UL);
            foreach (RingChamber candidate in map.Chambers)
            {
                if (candidate.Role != RingRole.Chest)
                    continue;
                for (int w = 0; w < candidate.Waves.Length; w++)
                {
                    var spawns = new List<RingSpawn>();
                    foreach (RingSpawn spawn in candidate.Waves[w].Spawns)
                        spawns.Add(new RingSpawn(
                            spawn.Pattern, spawn.VariantId, false));
                    candidate.Waves[w] = new RingWave(spawns);
                }
            }
            AssertInvalid(map, "chest without elite");

            // Center passage that does not connect center to corridor.
            map = RingMapGenerator.Generate(42UL);
            map.Doors[map.CenterDoorId].PassageRect =
                new FloatRect(-1.2f, -6f, 2.4f, 1.5f);
            AssertInvalid(map, "broken center passage");

            // Area rect disagreeing with its chamber.
            map = RingMapGenerator.Generate(42UL);
            map.Areas[map.Chambers[0].AreaId].Rect =
                new FloatRect(0f, 0f, 14f, 9f);
            AssertInvalid(map, "area rect mismatch");

            // Toll hybrids of a single pattern.
            map = RingMapGenerator.Generate(42UL);
            chamber = map.Chambers[0];
            chamber.TollSpawns[1] = new RingSpawn(
                chamber.TollSpawns[0].Pattern,
                chamber.TollSpawns[0].VariantId, false);
            AssertInvalid(map, "single-pattern toll hybrids");

            // Undefined secret reward.
            map = RingMapGenerator.Generate(42UL);
            map.Secrets[0].Reward = (RingSecretReward)99;
            AssertInvalid(map, "undefined secret reward");

            // Extra companion that would break sub-wave hybridity: a seal
            // second wave has 4 spawns, so at tier 1 it splits 3+2 and
            // the trailing pair is (last base spawn, first extra).
            map = RingMapGenerator.Generate(42UL);
            foreach (RingChamber candidate in map.Chambers)
            {
                if (candidate.Role != RingRole.Seal)
                    continue;
                RingWave wave = candidate.Waves[1];
                EnemyPattern lastPattern =
                    wave.Spawns[wave.Spawns.Count - 1].Pattern;
                candidate.ExtraCompanions[1][0] = new RingSpawn(
                    lastPattern,
                    RingVariants.IdFor(candidate.Sector, lastPattern), false);
                break;
            }
            AssertInvalid(map, "extra companion breaks hybridity");

            // I-2: center segment on the north wall instead of exactly
            // on the south wall, with the passage stretched to match:
            // the gate would seal the wrong side of the boss chamber.
            map = RingMapGenerator.Generate(42UL);
            RingDoor centerDoor = map.Doors[map.CenterDoorId];
            centerDoor.SegmentA = new Float2(-1.2f, map.CenterRect.MaxY);
            centerDoor.SegmentB = new Float2(1.2f, map.CenterRect.MaxY);
            centerDoor.PassageRect = new FloatRect(
                -1.2f, -7.5f, 2.4f, map.CenterRect.MaxY + 7.5f);
            AssertInvalid(map, "center segment on the north wall");

            // I-2: center passage wider than the door segment.
            map = RingMapGenerator.Generate(42UL);
            centerDoor = map.Doors[map.CenterDoorId];
            centerDoor.PassageRect = new FloatRect(
                centerDoor.PassageRect.MinX - 0.5f,
                centerDoor.PassageRect.MinY,
                centerDoor.PassageRect.Width + 1f,
                centerDoor.PassageRect.Height);
            AssertInvalid(map, "center passage wider than the segment");

            // I-2: obstacle shrunk off its template (still inside the
            // chamber and clear of everything, but not the template).
            map = RingMapGenerator.Generate(42UL);
            chamber = map.Chambers[0];
            FloatRect obstacle = chamber.Obstacles[0];
            chamber.Obstacles[0] = new FloatRect(
                obstacle.MinX, obstacle.MinY,
                obstacle.Width - 0.2f, obstacle.Height);
            AssertInvalid(map, "obstacle off its template");

            // I-2: Secrets entry is a field-identical clone of the
            // socket instead of the socket itself, so alcove, reward
            // and chosen state could diverge between the two lists.
            map = RingMapGenerator.Generate(42UL);
            RingSecretSocket socket = map.Secrets[0];
            map.Secrets[0] = new RingSecretSocket
            {
                Id = socket.Id,
                ChamberId = socket.ChamberId,
                AlcoveRect = socket.AlcoveRect,
                WallSegmentA = socket.WallSegmentA,
                WallSegmentB = socket.WallSegmentB,
                IsChosen = socket.IsChosen,
                Reward = socket.Reward,
                AreaId = socket.AreaId,
                DoorId = socket.DoorId,
            };
            AssertInvalid(map, "Secrets clone instead of the socket");

            // I-2: two secret doors swapped in the array, so
            // Doors[i].Id != i and Doors[socket.DoorId] is the wrong
            // door for every index-based reader.
            map = RingMapGenerator.Generate(42UL);
            RingDoor swapped = map.Doors[11];
            map.Doors[11] = map.Doors[12];
            map.Doors[12] = swapped;
            AssertInvalid(map, "door id does not match its index");

            // I-2: interactable shifted off its derived point (still
            // inside the chamber and clear of obstacles).
            map = RingMapGenerator.Generate(42UL);
            chamber = map.Chambers[0];
            chamber.InteractablePoint = new Float2(
                chamber.InteractablePoint.X + 0.4f,
                chamber.InteractablePoint.Y);
            AssertInvalid(map, "interactable off its derived point");

            // I-2: spawn candidate shifted off its derived point
            // (still safe, but not the perimeter set).
            map = RingMapGenerator.Generate(42UL);
            chamber = map.Chambers[0];
            chamber.SpawnPoints[0] = new Float2(
                chamber.SpawnPoints[0].X + 0.3f,
                chamber.SpawnPoints[0].Y);
            AssertInvalid(map, "spawn candidate off its derived point");

            // Minor: elite no longer leads its (sub-)wave.
            map = RingMapGenerator.Generate(42UL);
            foreach (RingChamber candidate in map.Chambers)
            {
                if (candidate.Role != RingRole.Seal)
                    continue;
                var spawns = new List<RingSpawn>(candidate.Waves[1].Spawns);
                Assert.IsTrue(spawns[0].IsElite,
                    "Generated seal wave must lead with its elite");
                RingSpawn elite = spawns[0];
                spawns[0] = spawns[1];
                spawns[1] = elite;
                candidate.Waves[1] = new RingWave(spawns);
                break;
            }
            AssertInvalid(map, "elite does not lead its sub-wave");
        }

        private static void AssertValid(RingMap map)
        {
            string error;
            Assert.IsTrue(RingMapGenerator.Validate(map, out error),
                "Expected valid map: " + error);
        }

        private static void AssertInvalid(RingMap map, string what)
        {
            string error;
            Assert.IsFalse(RingMapGenerator.Validate(map, out error),
                "Validate accepted a map with " + what);
            Assert.IsNotNull(error);
        }
    }
}
