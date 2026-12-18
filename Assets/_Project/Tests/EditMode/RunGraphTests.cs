using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    public class RunGraphTests
    {
        // Structural signature only: Seed and SeedCode are excluded on
        // purpose, so "different seeds, different graphs" cannot pass
        // trivially through the seed fields themselves.
        private static string Signature(RunGraph graph)
        {
            var sb = new StringBuilder();
            sb.Append(graph.GeneratorVersion)
                .Append('|').Append(graph.EntryId).Append('|').Append(graph.BossId);
            foreach (RunNode node in graph.Nodes)
            {
                sb.Append('|').Append(node.Id).Append(':').Append((int)node.Kind)
                    .Append(':').Append(node.Depth)
                    .Append(':').Append(node.TemplateIndex)
                    .Append(':').Append(node.EnemyBudget)
                    .Append(":[");
                for (int i = 0; i < node.Next.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(node.Next[i]);
                }
                sb.Append(']');
            }
            return sb.ToString();
        }

        private static List<List<RunNode>> AllPaths(RunGraph graph)
        {
            var paths = new List<List<RunNode>>();
            var current = new List<RunNode>();
            CollectPaths(graph, graph.Nodes[graph.EntryId], current, paths);
            return paths;
        }

        private static void CollectPaths(
            RunGraph graph, RunNode node, List<RunNode> current, List<List<RunNode>> paths)
        {
            current.Add(node);
            if (node.Id == graph.BossId)
            {
                paths.Add(new List<RunNode>(current));
            }
            else
            {
                foreach (int nextId in node.Next)
                    CollectPaths(graph, graph.Nodes[nextId], current, paths);
            }
            current.RemoveAt(current.Count - 1);
        }

        private static bool ExistsPathAvoiding(RunGraph graph, params RoomKind[] banned)
        {
            var bannedSet = new HashSet<RoomKind>(banned);
            var visited = new HashSet<int>();
            var stack = new Stack<int>();
            if (!bannedSet.Contains(graph.Nodes[graph.EntryId].Kind))
                stack.Push(graph.EntryId);
            while (stack.Count > 0)
            {
                int id = stack.Pop();
                if (!visited.Add(id))
                    continue;
                if (id == graph.BossId)
                    return true;
                foreach (int nextId in graph.Nodes[id].Next)
                {
                    if (!bannedSet.Contains(graph.Nodes[nextId].Kind))
                        stack.Push(nextId);
                }
            }
            return false;
        }

        private static int CountKind(RunGraph graph, RoomKind kind)
        {
            int count = 0;
            foreach (RunNode node in graph.Nodes)
                if (node.Kind == kind)
                    count++;
            return count;
        }

        [Test]
        public void Generate_SameSeed_ProducesIdenticalGraph()
        {
            RunGraph a = RunGraphGenerator.Generate(123456789UL);
            RunGraph b = RunGraphGenerator.Generate(123456789UL);
            Assert.AreEqual(Signature(a), Signature(b));
        }

        [Test]
        public void Generate_DifferentSeeds_ProduceDifferentGraphs()
        {
            var signatures = new HashSet<string>();
            for (ulong seed = 0; seed < 50; seed++)
                signatures.Add(Signature(RunGraphGenerator.Generate(seed)));
            Assert.GreaterOrEqual(signatures.Count, 45,
                "50 seeds produced only " + signatures.Count + " distinct graphs");
        }

        [Test]
        public void Generate_SeedCode_HasVersionAndThirteenBase32Chars()
        {
            var codes = new HashSet<string>();
            for (ulong seed = 0; seed < 100; seed++)
            {
                RunGraph graph = RunGraphGenerator.Generate(seed);
                Assert.AreEqual(1, graph.GeneratorVersion);
                // 13 base32 chars carry the full 64-bit seed; the first
                // char only holds the top 4 bits, so it is 0-9 or A-F.
                // Alphabet excludes ambiguous I, L, O and U.
                Assert.IsTrue(Regex.IsMatch(
                        graph.SeedCode,
                        "^v1-[0-9A-F][0-9ABCDEFGHJKMNPQRSTVWXYZ]{12}$"),
                    "Seed " + seed + " produced code '" + graph.SeedCode + "'");
                Assert.AreEqual(seed, graph.Seed);
                Assert.IsTrue(codes.Add(graph.SeedCode),
                    "Seed code '" + graph.SeedCode + "' repeats for seed " + seed);
            }
        }

        [Test]
        public void SeedCode_RoundTripsFullSeed()
        {
            var seeds = new List<ulong> { 0UL, 1UL, 2UL, ulong.MaxValue, ulong.MaxValue - 1, 0xDEADBEEFCAFEBABEUL };
            var rng = new SplitMix64(20261212UL);
            for (int i = 0; i < 200; i++)
                seeds.Add(rng.NextUInt64());

            var codes = new HashSet<string>();
            foreach (ulong seed in seeds)
            {
                string code = RunGraphGenerator.MakeSeedCode(seed);
                Assert.IsTrue(codes.Add(code), "Code '" + code + "' repeats");
                ulong parsed;
                int version;
                Assert.IsTrue(RunGraphGenerator.TryParseSeedCode(code, out parsed, out version),
                    "Own code '" + code + "' does not parse");
                Assert.AreEqual(seed, parsed, "Round-trip changed the seed for '" + code + "'");
                Assert.AreEqual(1, version);
                Assert.AreEqual(code, RunGraphGenerator.Generate(seed).SeedCode,
                    "Graph seed code differs from the standalone encoding");
            }
        }

        [Test]
        public void TryParseSeedCode_RejectsInvalidCodes()
        {
            string valid = RunGraphGenerator.MakeSeedCode(12345UL);
            string payload = valid.Substring(3);
            string[] invalid =
            {
                null, "", "   ", "v1", "v1-", "v1-" + payload.Substring(1),
                "v1-" + payload + "0", payload, "1-" + payload, "x1-" + payload,
                "v01-" + payload, "v-1" + payload, "v1_" + payload,
                "v1-" + payload.Substring(0, 12) + "I",
                "v1-" + payload.Substring(0, 12) + "L",
                "v1-" + payload.Substring(0, 12) + "O",
                "v1-" + payload.Substring(0, 12) + "U",
                "v1-" + payload.Substring(0, 12) + "-",
                "v1-G" + payload.Substring(1), // first char beyond 4 bits: overflow
                "v1-Z" + payload.Substring(1),
            };
            foreach (string code in invalid)
            {
                ulong seed;
                int version;
                Assert.IsFalse(RunGraphGenerator.TryParseSeedCode(code, out seed, out version),
                    "Invalid code '" + (code ?? "<null>") + "' parsed as seed " + seed);
            }

            // Unknown generator version: rejected, but the version is
            // reported so the UI can warn instead of guessing.
            ulong unknownSeed;
            int unknownVersion;
            Assert.IsFalse(RunGraphGenerator.TryParseSeedCode(
                "v2-" + payload, out unknownSeed, out unknownVersion));
            Assert.AreEqual(2, unknownVersion);
            Assert.IsFalse(RunGraphGenerator.TryParseSeedCode(
                "v0-" + payload, out unknownSeed, out unknownVersion));
            Assert.AreEqual(0, unknownVersion);
        }

        [Test]
        public void TryParseSeedCode_AcceptsLowercaseAndSurroundingSpaces()
        {
            string code = RunGraphGenerator.MakeSeedCode(987654321UL);
            ulong seed;
            int version;
            Assert.IsTrue(RunGraphGenerator.TryParseSeedCode(
                "  " + code.ToLowerInvariant() + " ", out seed, out version));
            Assert.AreEqual(987654321UL, seed);
            Assert.AreEqual(1, version);
        }

        [Test]
        public void DeriveSubSeed_IsDeterministicAndPurposeSpecific()
        {
            var seen = new HashSet<ulong>();
            for (int purpose = 1; purpose <= 5; purpose++)
            {
                ulong sub = RunGraphGenerator.DeriveSubSeed(42UL, purpose);
                Assert.AreEqual(sub, RunGraphGenerator.DeriveSubSeed(42UL, purpose),
                    "Purpose " + purpose + " is not deterministic");
                Assert.IsTrue(seen.Add(sub), "Purpose " + purpose + " collides with another purpose");
                Assert.AreNotEqual(sub, RunGraphGenerator.DeriveSubSeed(43UL, purpose),
                    "Purpose " + purpose + " ignores the run seed");
            }
        }

        [Test]
        public void Generate_ExtremeSeeds_AreValid()
        {
            foreach (ulong seed in new[] { 0UL, 1UL, ulong.MaxValue, 0xDEADBEEFCAFEBABEUL })
            {
                RunGraph graph = RunGraphGenerator.Generate(seed);
                string error;
                Assert.IsTrue(RunGraphGenerator.Validate(graph, out error),
                    "Seed " + seed + " invalid: " + error);
            }
        }

        [Test]
        public void SeedSweep_500Seeds_AllDesignGuaranteesHold()
        {
            var signatures = new HashSet<string>();
            var seedCodes = new HashSet<string>();
            int minPath = int.MaxValue;
            int maxPath = int.MinValue;
            int minCombat = int.MaxValue;
            int maxCombat = int.MinValue;

            for (ulong seed = 0; seed < 500; seed++)
            {
                RunGraph graph = RunGraphGenerator.Generate(seed);
                string where = "seed " + seed + " (" + graph.SeedCode + "): ";

                string error;
                Assert.IsTrue(RunGraphGenerator.Validate(graph, out error),
                    where + "Validate failed: " + error);

                signatures.Add(Signature(graph));
                seedCodes.Add(graph.SeedCode);

                Assert.AreEqual(1, CountKind(graph, RoomKind.Entry), where + "entry not unique");
                Assert.AreEqual(1, CountKind(graph, RoomKind.Boss), where + "boss not unique");
                Assert.AreEqual(RoomKind.Entry, graph.Nodes[graph.EntryId].Kind, where + "EntryId kind");
                Assert.AreEqual(RoomKind.Boss, graph.Nodes[graph.BossId].Kind, where + "BossId kind");
                Assert.AreEqual(0, graph.Nodes[graph.BossId].Next.Length, where + "boss has exits");

                // Rhythm guarantees: the first choice always offers a
                // combat room, some path reaches a shop, and elite/rest
                // appear at most once each.
                bool firstChoiceHasCombat = false;
                foreach (int nextId in graph.Nodes[graph.EntryId].Next)
                    if (graph.Nodes[nextId].Kind == RoomKind.Combat)
                        firstChoiceHasCombat = true;
                Assert.IsTrue(firstChoiceHasCombat,
                    where + "first choice has no combat option");
                Assert.GreaterOrEqual(CountKind(graph, RoomKind.Shop), 1,
                    where + "graph has no shop on any path");
                Assert.LessOrEqual(CountKind(graph, RoomKind.Elite), 1,
                    where + "more than one elite room");
                Assert.LessOrEqual(CountKind(graph, RoomKind.Rest), 1,
                    where + "more than one rest room");

                List<List<RunNode>> paths = AllPaths(graph);
                Assert.IsNotEmpty(paths, where + "boss unreachable");
                foreach (List<RunNode> path in paths)
                {
                    Assert.GreaterOrEqual(path.Count, 8, where + "path shorter than 8 rooms");
                    Assert.LessOrEqual(path.Count, 12, where + "path longer than 12 rooms");
                    minPath = Math.Min(minPath, path.Count);
                    maxPath = Math.Max(maxPath, path.Count);

                    int combatRooms = 0;
                    foreach (RunNode node in path)
                        if (node.Kind == RoomKind.Combat)
                            combatRooms++;
                    Assert.GreaterOrEqual(combatRooms, 4,
                        where + "path visits only " + combatRooms + " combat rooms");
                    Assert.LessOrEqual(combatRooms, 6,
                        where + "path visits " + combatRooms + " combat rooms");
                    minCombat = Math.Min(minCombat, combatRooms);
                    maxCombat = Math.Max(maxCombat, combatRooms);

                    RoomKind beforeBoss = path[path.Count - 2].Kind;
                    Assert.IsTrue(beforeBoss == RoomKind.Shop || beforeBoss == RoomKind.Chest,
                        where + "room before boss is " + beforeBoss);

                    for (int i = 1; i < path.Count; i++)
                    {
                        Assert.AreEqual(path[i - 1].Depth + 1, path[i].Depth,
                            where + "edge does not advance exactly one depth (cycle risk)");
                        Assert.IsFalse(
                            path[i - 1].Kind == RoomKind.Elite && path[i].Kind == RoomKind.Elite,
                            where + "two elites in a row");
                    }
                }

                if (CountKind(graph, RoomKind.Elite) > 0)
                    Assert.IsTrue(ExistsPathAvoiding(graph, RoomKind.Elite),
                        where + "elite is mandatory");
                if (CountKind(graph, RoomKind.Rest) > 0)
                    Assert.IsTrue(ExistsPathAvoiding(graph, RoomKind.Rest),
                        where + "rest is mandatory");
                Assert.IsTrue(ExistsPathAvoiding(graph, RoomKind.Elite, RoomKind.Rest),
                    where + "no path avoids both elite and rest");

                bool hasFork = false;
                foreach (RunNode node in graph.Nodes)
                {
                    if (node.Next.Length >= 2)
                        hasFork = true;
                    Assert.GreaterOrEqual(node.TemplateIndex, 0, where + "negative template");
                    Assert.GreaterOrEqual(node.EnemyBudget, 0, where + "negative budget");
                    if (node.Kind == RoomKind.Entry || node.Kind == RoomKind.Shop ||
                        node.Kind == RoomKind.Rest)
                        Assert.AreEqual(0, node.EnemyBudget,
                            where + node.Kind + " room has an enemy budget");
                }
                Assert.IsTrue(hasFork, where + "no real fork");
                Assert.Greater(graph.Nodes.Length, paths[0].Count,
                    where + "no branch is ever lost (nodes == path length)");
            }

            Assert.GreaterOrEqual(signatures.Count, 450,
                "500 seeds produced only " + signatures.Count + " distinct graphs");
            Assert.AreEqual(500, seedCodes.Count,
                "seed codes must be unique per seed (full 64-bit encoding)");
            Assert.AreEqual(8, minPath, "shortest path over the sweep");
            Assert.AreEqual(12, maxPath, "longest path over the sweep");
            Assert.AreEqual(4, minCombat, "fewest combat rooms on any path in the sweep");
            Assert.AreEqual(6, maxCombat, "most combat rooms on any path in the sweep");
        }

        [Test]
        public void Validate_RejectsNullAndBrokenGraphs()
        {
            string error;
            Assert.IsFalse(RunGraphGenerator.Validate(null, out error));
            Assert.IsNotEmpty(error);

            RunGraph noBoss = RunGraphGenerator.Generate(7UL);
            noBoss.Nodes[noBoss.BossId].Kind = RoomKind.Combat;
            Assert.IsFalse(RunGraphGenerator.Validate(noBoss, out error),
                "Graph without a boss kind validated");
            Assert.IsNotEmpty(error);

            RunGraph cycle = RunGraphGenerator.Generate(7UL);
            RunNode preBoss = null;
            foreach (RunNode node in cycle.Nodes)
                foreach (int nextId in node.Next)
                    if (nextId == cycle.BossId)
                        preBoss = node;
            Assert.IsNotNull(preBoss);
            preBoss.Next = new[] { cycle.EntryId };
            Assert.IsFalse(RunGraphGenerator.Validate(cycle, out error),
                "Graph with an edge back to the entry validated");

            RunGraph badCode = RunGraphGenerator.Generate(7UL);
            badCode.SeedCode = "not-a-code";
            Assert.IsFalse(RunGraphGenerator.Validate(badCode, out error),
                "Graph with a malformed seed code validated");

            RunGraph noCombat = RunGraphGenerator.Generate(7UL);
            foreach (RunNode node in noCombat.Nodes)
                if (node.Kind == RoomKind.Combat)
                    node.Kind = RoomKind.Chest;
            Assert.IsFalse(RunGraphGenerator.Validate(noCombat, out error),
                "Graph with no combat rooms validated");

            RunGraph noShop = RunGraphGenerator.Generate(7UL);
            foreach (RunNode node in noShop.Nodes)
                if (node.Kind == RoomKind.Shop)
                    node.Kind = RoomKind.Chest;
            Assert.IsFalse(RunGraphGenerator.Validate(noShop, out error),
                "Graph with no shop validated");

            RunGraph noFirstCombat = RunGraphGenerator.Generate(7UL);
            foreach (int nextId in noFirstCombat.Nodes[noFirstCombat.EntryId].Next)
                if (noFirstCombat.Nodes[nextId].Kind == RoomKind.Combat)
                    noFirstCombat.Nodes[nextId].Kind = RoomKind.Chest;
            Assert.IsFalse(RunGraphGenerator.Validate(noFirstCombat, out error),
                "Graph whose first choice has no combat validated");
        }
    }
}
