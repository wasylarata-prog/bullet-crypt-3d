using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>
    /// A generated run: a layered DAG of rooms from entry to boss.
    /// Deterministic from <see cref="Seed"/>; <see cref="SeedCode"/> is the
    /// shareable form (generator version + the full 64-bit seed in
    /// base32), so a code another player types in reproduces this run.
    /// </summary>
    public sealed class RunGraph
    {
        public ulong Seed { get; set; }
        public int GeneratorVersion { get; set; }
        public RunNode[] Nodes { get; set; }
        public int EntryId { get; set; }
        public int BossId { get; set; }
        public string SeedCode { get; set; }
    }

    /// <summary>
    /// Deterministic run-graph generator (design sections 4 and 8): two
    /// blocks of layered rooms, every entry-to-boss path visits 8-12
    /// rooms of which 4-6 are combat, the first choice always offers a
    /// combat room, some path always reaches a shop, a shop or chest
    /// always sits right before the boss, and elite/rest rooms are unique
    /// and only ever appear as one side of a fork so they are never
    /// mandatory. Combat bounds hold by construction: intermediate
    /// layers are forced-combat (every option combat), optional-combat
    /// (combat beside something else) or zero-combat, with counts chosen
    /// so the minimum and maximum over all paths stay inside 4-6.
    /// Randomness comes from per-purpose sub-seeds of the run seed, so loot
    /// or upgrade rolls can never reshuffle the map. Candidates are checked
    /// with <see cref="Validate"/> and regenerated from a derived seed with
    /// a capped number of attempts; an invalid graph is never returned.
    /// </summary>
    public static class RunGraphGenerator
    {
        public const int CurrentGeneratorVersion = 1;
        public const int MinRoomsPerPath = 8;
        public const int MaxRoomsPerPath = 12;
        public const int MinCombatPerPath = 4;
        public const int MaxCombatPerPath = 6;

        // Sub-seed purposes. Fixed forever: changing them reshuffles every
        // shared seed, so new purposes get new numbers.
        public const int PurposeGraph = 1;
        public const int PurposeTemplates = 2;
        public const int PurposeLoot = 3;
        public const int PurposeUpgrades = 4;
        public const int PurposeShop = 5;

        private const int MaxAttempts = 64;
        private const string SeedCodeAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        /// <summary>
        /// Derives an independent deterministic stream seed for one purpose
        /// (graph, templates, loot, upgrades, shop) from the run seed.
        /// </summary>
        public static ulong DeriveSubSeed(ulong seed, int purpose)
        {
            if (purpose <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(purpose), "Purpose must be positive.");
            unchecked
            {
                ulong mixed = seed ^ ((ulong)purpose * 0xBF58476D1CE4E5B9UL);
                var rng = new SplitMix64(mixed);
                return rng.NextUInt64();
            }
        }

        /// <summary>
        /// Generates the run graph for <paramref name="seed"/>. Same seed,
        /// same graph, on every platform and version of the generator.
        /// Throws if no valid candidate is found within the attempt cap
        /// (unreachable with the current construction, which is valid by
        /// design; the cap exists so a future rule change fails loudly
        /// instead of looping or shipping an impossible run).
        /// </summary>
        public static RunGraph Generate(ulong seed)
        {
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                ulong workSeed = attempt == 0
                    ? seed
                    : DeriveSubSeed(seed, 1000 + attempt);
                RunGraph candidate = Build(seed, workSeed);
                string error;
                if (Validate(candidate, out error))
                    return candidate;
            }
            throw new InvalidOperationException(
                "Could not generate a valid run graph for seed " + seed +
                " after " + MaxAttempts + " attempts.");
        }

        private static RunGraph Build(ulong seed, ulong workSeed)
        {
            var rng = new SplitMix64(DeriveSubSeed(workSeed, PurposeGraph));

            int pathRooms = MinRoomsPerPath + rng.NextInt(MaxRoomsPerPath - MinRoomsPerPath + 1);
            int bossDepth = pathRooms - 1;
            int preBossDepth = bossDepth - 1;
            int midDepth = bossDepth / 2;

            // Intermediate layers (depths 1..lastIntermediate) are typed
            // by how much combat they force on every path through them:
            // forced (every option combat), optional (combat beside
            // something else) or zero (no combat option). Choosing the
            // counts first is what guarantees 4-6 combat rooms on every
            // path, however the player branches.
            int lastIntermediate = preBossDepth - 1;
            int intermediateCount = lastIntermediate;

            // Elite (block 2) and rest are unique fork options. The
            // shortest run has only one non-forced layer to spare, so it
            // offers one of the two; longer runs offer both.
            bool hasElite;
            bool hasRest;
            if (intermediateCount >= MinCombatPerPath + 2)
            {
                hasElite = true;
                hasRest = true;
            }
            else
            {
                hasElite = rng.NextInt(2) == 0;
                hasRest = !hasElite;
            }
            int specialCount = (hasElite ? 1 : 0) + (hasRest ? 1 : 0);

            int minForced = Math.Max(MinCombatPerPath, intermediateCount - 4);
            int maxForced = Math.Min(
                MaxCombatPerPath, intermediateCount - specialCount);
            int forcedCount = minForced + rng.NextInt(maxForced - minForced + 1);
            int genericCount = intermediateCount - forcedCount - specialCount;

            const int SlotForced = 0;
            const int SlotGeneric = 1;
            const int SlotElite = 2;
            const int SlotRest = 3;
            var slots = new int[bossDepth + 1];

            int eliteDepth = -1;
            if (hasElite)
            {
                eliteDepth = midDepth + 1 +
                    rng.NextInt(lastIntermediate - midDepth);
                slots[eliteDepth] = SlotElite;
            }
            if (hasRest)
            {
                var restCandidates = new List<int>();
                for (int depth = 2; depth <= lastIntermediate; depth++)
                    if (depth != eliteDepth)
                        restCandidates.Add(depth);
                slots[restCandidates[rng.NextInt(restCandidates.Count)]] = SlotRest;
            }

            var freeDepths = new List<int>();
            for (int depth = 1; depth <= lastIntermediate; depth++)
                if (slots[depth] == SlotForced)
                    freeDepths.Add(depth);
            Shuffle(freeDepths, ref rng);
            for (int i = 0; i < genericCount; i++)
                slots[freeDepths[i]] = SlotGeneric;
            // A generic first layer must be optional-combat (below), which
            // needs combat headroom; with six forced layers there is
            // none, so the first layer stays forced-combat instead.
            if (slots[1] == SlotGeneric && forcedCount >= MaxCombatPerPath)
            {
                for (int depth = 2; depth <= lastIntermediate; depth++)
                {
                    if (slots[depth] != SlotForced)
                        continue;
                    slots[depth] = SlotGeneric;
                    slots[1] = SlotForced;
                    break;
                }
            }

            // Decide which non-forced layers offer combat as one side of
            // the fork. The rest offer no combat at all. A generic first
            // layer is always optional-combat, so the first choice always
            // includes a combat room.
            var nonForcedDepths = new List<int>();
            for (int depth = 1; depth <= lastIntermediate; depth++)
                if (slots[depth] != SlotForced)
                    nonForcedDepths.Add(depth);
            int maxOptional = MaxCombatPerPath - forcedCount;
            int optionalCount = rng.NextInt(
                Math.Min(maxOptional, nonForcedDepths.Count) + 1);
            if (slots[1] == SlotGeneric && optionalCount == 0)
                optionalCount = 1;
            var optionalDepths = new HashSet<int>();
            if (slots[1] == SlotGeneric)
                optionalDepths.Add(1);
            Shuffle(nonForcedDepths, ref rng);
            foreach (int depth in nonForcedDepths)
            {
                if (optionalDepths.Count >= optionalCount)
                    break;
                optionalDepths.Add(depth);
            }

            var kinds = new RoomKind[bossDepth + 1][];
            kinds[0] = new[] { RoomKind.Entry };
            kinds[preBossDepth] = new[] { rng.NextInt(2) == 0 ? RoomKind.Shop : RoomKind.Chest };
            kinds[bossDepth] = new[] { RoomKind.Boss };
            for (int depth = 1; depth <= lastIntermediate; depth++)
            {
                bool offersCombat = optionalDepths.Contains(depth);
                switch (slots[depth])
                {
                    case SlotElite:
                        kinds[depth] = Pair(
                            RoomKind.Elite,
                            offersCombat ? RoomKind.Combat : ChestOrShop(ref rng),
                            ref rng);
                        break;
                    case SlotRest:
                        kinds[depth] = Pair(
                            RoomKind.Rest,
                            offersCombat ? RoomKind.Combat : ChestOrShop(ref rng),
                            ref rng);
                        break;
                    case SlotGeneric:
                        kinds[depth] = offersCombat
                            ? Pair(RoomKind.Combat, ChestOrShop(ref rng), ref rng)
                            : Pair(
                                RoomKind.Chest,
                                rng.NextInt(100) < 70 ? RoomKind.Shop : RoomKind.Chest,
                                ref rng);
                        break;
                    default:
                        kinds[depth] = rng.NextInt(100) < 45
                            ? new[] { RoomKind.Combat, RoomKind.Combat }
                            : new[] { RoomKind.Combat };
                        break;
                }
            }

            EnsureShop(kinds, lastIntermediate, preBossDepth, ref rng);

            // Guarantee at least one fork per block (design section 8).
            // Non-forced layers are always forks, so a block without one
            // is all forced-combat singles and widening one keeps the
            // combat count unchanged.
            EnsureFork(kinds, 1, midDepth, ref rng);
            EnsureFork(kinds, midDepth + 1, lastIntermediate, ref rng);

            // Materialize nodes layer by layer; ids are assigned in depth
            // order and edges connect each layer to the whole next layer.
            var nodes = new List<RunNode>();
            var layerStart = new int[bossDepth + 1];
            for (int depth = 0; depth <= bossDepth; depth++)
            {
                layerStart[depth] = nodes.Count;
                for (int i = 0; i < kinds[depth].Length; i++)
                {
                    nodes.Add(new RunNode
                    {
                        Id = nodes.Count,
                        Kind = kinds[depth][i],
                        Depth = depth,
                        Next = new int[0],
                    });
                }
            }
            for (int depth = 0; depth < bossDepth; depth++)
            {
                int nextStart = layerStart[depth + 1];
                int nextCount = kinds[depth + 1].Length;
                for (int i = 0; i < kinds[depth].Length; i++)
                {
                    var next = new int[nextCount];
                    for (int j = 0; j < nextCount; j++)
                        next[j] = nextStart + j;
                    nodes[layerStart[depth] + i].Next = next;
                }
            }

            // Templates and enemy budgets use their own stream so tuning
            // loot or upgrades never reshuffles rooms, and vice versa.
            var templateRng = new SplitMix64(DeriveSubSeed(workSeed, PurposeTemplates));
            var budgetRng = new SplitMix64(
                DeriveSubSeed(workSeed, PurposeTemplates) ^ 0xB5297A4D3F84D5B5UL);
            foreach (RunNode node in nodes)
            {
                switch (node.Kind)
                {
                    case RoomKind.Combat:
                        node.TemplateIndex = templateRng.NextInt(6);
                        node.EnemyBudget = Math.Min(8, 3 + node.Depth / 3 + budgetRng.NextInt(3));
                        break;
                    case RoomKind.Elite:
                        node.TemplateIndex = templateRng.NextInt(2);
                        node.EnemyBudget = 6 + budgetRng.NextInt(3);
                        break;
                    case RoomKind.Boss:
                        node.TemplateIndex = 0;
                        node.EnemyBudget = 1;
                        break;
                    default:
                        node.TemplateIndex = 0;
                        node.EnemyBudget = 0;
                        break;
                }
            }

            return new RunGraph
            {
                Seed = seed,
                GeneratorVersion = CurrentGeneratorVersion,
                Nodes = nodes.ToArray(),
                EntryId = 0,
                BossId = nodes.Count - 1,
                SeedCode = MakeSeedCode(seed),
            };
        }

        private static void EnsureFork(
            RoomKind[][] kinds, int fromDepth, int toDepth, ref SplitMix64 rng)
        {
            for (int depth = fromDepth; depth <= toDepth; depth++)
                if (kinds[depth].Length >= 2)
                    return;
            int widen = fromDepth + rng.NextInt(toDepth - fromDepth + 1);
            kinds[widen] = new[] { RoomKind.Combat, RoomKind.Combat };
        }

        /// <summary>
        /// Guarantees a shop on some path: if no layer rolled one, a
        /// chest option (preferably past the first choice, where the
        /// player has Rat Coin to spend) becomes the shop; if there is no
        /// chest either, the pre-boss room is the shop.
        /// </summary>
        private static void EnsureShop(
            RoomKind[][] kinds, int lastIntermediate, int preBossDepth,
            ref SplitMix64 rng)
        {
            foreach (RoomKind[] layer in kinds)
                foreach (RoomKind kind in layer)
                    if (kind == RoomKind.Shop)
                        return;

            var chestDepths = new List<int>();
            for (int depth = 2; depth <= lastIntermediate; depth++)
                if (Array.IndexOf(kinds[depth], RoomKind.Chest) >= 0)
                    chestDepths.Add(depth);
            if (chestDepths.Count == 0 &&
                Array.IndexOf(kinds[1], RoomKind.Chest) >= 0)
                chestDepths.Add(1);
            if (chestDepths.Count == 0)
            {
                kinds[preBossDepth] = new[] { RoomKind.Shop };
                return;
            }
            int depthToConvert = chestDepths[rng.NextInt(chestDepths.Count)];
            int chestIndex = Array.IndexOf(kinds[depthToConvert], RoomKind.Chest);
            kinds[depthToConvert][chestIndex] = RoomKind.Shop;
        }

        private static RoomKind ChestOrShop(ref SplitMix64 rng)
        {
            return rng.NextInt(100) < 40 ? RoomKind.Shop : RoomKind.Chest;
        }

        private static void Shuffle(List<int> list, ref SplitMix64 rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                int swap = list[i];
                list[i] = list[j];
                list[j] = swap;
            }
        }

        private static RoomKind[] Pair(RoomKind a, RoomKind b, ref SplitMix64 rng)
        {
            return rng.NextInt(2) == 0
                ? new[] { a, b }
                : new[] { b, a };
        }

        /// <summary>
        /// Encodes a seed as its shareable code: "v" + generator version
        /// + "-" + the full 64-bit seed in 13 base32 characters (the
        /// alphabet excludes ambiguous I, L, O and U; the first character
        /// carries only the top 4 bits). Different seeds always produce
        /// different codes, and <see cref="TryParseSeedCode"/> recovers
        /// the exact seed.
        /// </summary>
        public static string MakeSeedCode(ulong seed)
        {
            var chars = new char[13];
            ulong remaining = seed;
            for (int i = chars.Length - 1; i >= 0; i--)
            {
                chars[i] = SeedCodeAlphabet[(int)(remaining & 31UL)];
                remaining >>= 5;
            }
            return "v" + CurrentGeneratorVersion + "-" + new string(chars);
        }

        /// <summary>
        /// Parses a shareable seed code back to its seed. Accepts
        /// surrounding whitespace and lowercase. Returns false for any
        /// malformed code and for a generator version this build does
        /// not know; in the version case <paramref name="version"/>
        /// still reports the code's version so the UI can warn that it
        /// may not reproduce the same run, while
        /// <paramref name="seed"/> stays 0.
        /// </summary>
        public static bool TryParseSeedCode(string code, out ulong seed, out int version)
        {
            seed = 0;
            version = 0;
            if (string.IsNullOrWhiteSpace(code))
                return false;
            string trimmed = code.Trim();
            if (trimmed.Length < 2 || (trimmed[0] != 'v' && trimmed[0] != 'V'))
                return false;
            int dash = trimmed.IndexOf('-');
            if (dash < 2)
                return false;
            string versionPart = trimmed.Substring(1, dash - 1);
            if (versionPart.Length > 1 && versionPart[0] == '0')
                return false;
            foreach (char c in versionPart)
                if (c < '0' || c > '9')
                    return false;
            int parsedVersion;
            if (!int.TryParse(versionPart, out parsedVersion))
                return false;
            version = parsedVersion;

            string payload = trimmed.Substring(dash + 1);
            if (payload.Length != 13)
                return false;
            ulong value = 0;
            for (int i = 0; i < payload.Length; i++)
            {
                int digit = SeedCodeAlphabet.IndexOf(char.ToUpperInvariant(payload[i]));
                if (digit < 0)
                    return false;
                // 13 base32 digits hold 65 bits; the first digit may
                // only use the low 4 or the value overflows 64 bits.
                if (i == 0 && digit > 15)
                    return false;
                value = (value << 5) | (ulong)digit;
            }

            if (parsedVersion != CurrentGeneratorVersion)
                return false;
            seed = value;
            return true;
        }

        /// <summary>
        /// Checks every design guarantee of a run graph: unique entry and
        /// boss, acyclic layered edges, 8-12 rooms on every path of which
        /// 4-6 are combat, first choice offers combat, a shop exists on
        /// some path, shop or chest before the boss, elite/rest unique,
        /// never mandatory and never two elites in a row, at least one
        /// real fork with a lost branch, and every room reachable from
        /// the entry and able to reach the boss. Returns false with a
        /// human-readable <paramref name="error"/> instead of throwing,
        /// so it can gate generated candidates.
        /// </summary>
        public static bool Validate(RunGraph graph, out string error)
        {
            error = null;
            if (graph == null)
            {
                error = "Graph is null.";
                return false;
            }
            if (graph.GeneratorVersion != CurrentGeneratorVersion)
            {
                error = "Unsupported generator version " + graph.GeneratorVersion + ".";
                return false;
            }
            if (graph.SeedCode != MakeSeedCode(graph.Seed))
            {
                error = "Seed code '" + graph.SeedCode + "' does not match the seed.";
                return false;
            }
            if (graph.Nodes == null || graph.Nodes.Length == 0)
            {
                error = "Graph has no nodes.";
                return false;
            }
            if (graph.EntryId < 0 || graph.EntryId >= graph.Nodes.Length ||
                graph.BossId < 0 || graph.BossId >= graph.Nodes.Length ||
                graph.EntryId == graph.BossId)
            {
                error = "Entry or boss id out of range.";
                return false;
            }

            int entryCount = 0;
            int bossCount = 0;
            int eliteCount = 0;
            int restCount = 0;
            int shopCount = 0;
            bool hasFork = false;
            for (int i = 0; i < graph.Nodes.Length; i++)
            {
                RunNode node = graph.Nodes[i];
                if (node == null)
                {
                    error = "Node " + i + " is null.";
                    return false;
                }
                if (node.Id != i)
                {
                    error = "Node at index " + i + " has id " + node.Id + ".";
                    return false;
                }
                if (!Enum.IsDefined(typeof(RoomKind), node.Kind))
                {
                    error = "Node " + i + " has undefined kind " + (int)node.Kind + ".";
                    return false;
                }
                if (node.Depth < 0 || node.TemplateIndex < 0 || node.EnemyBudget < 0)
                {
                    error = "Node " + i + " has a negative depth, template or budget.";
                    return false;
                }
                if (node.Next == null)
                {
                    error = "Node " + i + " has null Next.";
                    return false;
                }
                if (node.Kind == RoomKind.Entry) entryCount++;
                if (node.Kind == RoomKind.Boss) bossCount++;
                if (node.Kind == RoomKind.Elite) eliteCount++;
                if (node.Kind == RoomKind.Rest) restCount++;
                if (node.Kind == RoomKind.Shop) shopCount++;
                if (node.Next.Length >= 2) hasFork = true;
                if ((node.Kind == RoomKind.Entry || node.Kind == RoomKind.Shop ||
                     node.Kind == RoomKind.Rest) && node.EnemyBudget != 0)
                {
                    error = "Safe room " + i + " (" + node.Kind + ") has an enemy budget.";
                    return false;
                }

                var seenNext = new HashSet<int>();
                foreach (int nextId in node.Next)
                {
                    if (nextId < 0 || nextId >= graph.Nodes.Length || graph.Nodes[nextId] == null)
                    {
                        error = "Node " + i + " points to missing node " + nextId + ".";
                        return false;
                    }
                    if (!seenNext.Add(nextId))
                    {
                        error = "Node " + i + " lists node " + nextId + " twice.";
                        return false;
                    }
                    if (graph.Nodes[nextId].Depth != node.Depth + 1)
                    {
                        error = "Edge " + i + " -> " + nextId +
                                " does not advance exactly one depth.";
                        return false;
                    }
                    if (node.Kind == RoomKind.Elite &&
                        graph.Nodes[nextId].Kind == RoomKind.Elite)
                    {
                        error = "Two elites in a row at node " + i + ".";
                        return false;
                    }
                }
                if (node.Kind == RoomKind.Boss && node.Next.Length != 0)
                {
                    error = "Boss node " + i + " has exits.";
                    return false;
                }
                if (node.Kind != RoomKind.Boss && node.Next.Length == 0)
                {
                    error = "Node " + i + " (" + node.Kind + ") is a dead end.";
                    return false;
                }
            }

            if (entryCount != 1 || bossCount != 1)
            {
                error = "Expected exactly one entry and one boss, got " +
                        entryCount + " and " + bossCount + ".";
                return false;
            }
            if (eliteCount > 1 || restCount > 1)
            {
                error = "Elite and rest rooms must be unique, got " +
                        eliteCount + " elites and " + restCount + " rests.";
                return false;
            }
            if (shopCount == 0)
            {
                error = "Graph has no shop on any path.";
                return false;
            }
            RunNode entry = graph.Nodes[graph.EntryId];
            RunNode boss = graph.Nodes[graph.BossId];
            if (entry.Kind != RoomKind.Entry || entry.Depth != 0)
            {
                error = "EntryId does not point to the depth-0 entry room.";
                return false;
            }
            if (boss.Kind != RoomKind.Boss)
            {
                error = "BossId does not point to the boss room.";
                return false;
            }

            int pathRooms = boss.Depth + 1;
            if (pathRooms < MinRoomsPerPath || pathRooms > MaxRoomsPerPath)
            {
                error = "Every path visits " + pathRooms + " rooms, outside " +
                        MinRoomsPerPath + "-" + MaxRoomsPerPath + ".";
                return false;
            }
            if (!hasFork)
            {
                error = "Graph has no fork.";
                return false;
            }
            if (graph.Nodes.Length <= pathRooms)
            {
                error = "Graph has no branch that can be lost.";
                return false;
            }
            foreach (RunNode node in graph.Nodes)
            {
                if (node.Depth == boss.Depth - 1 &&
                    node.Kind != RoomKind.Shop && node.Kind != RoomKind.Chest)
                {
                    error = "Room " + node.Id + " before the boss is " + node.Kind +
                            ", not shop or chest.";
                    return false;
                }
            }

            bool firstChoiceHasCombat = false;
            foreach (int nextId in entry.Next)
                if (graph.Nodes[nextId].Kind == RoomKind.Combat)
                    firstChoiceHasCombat = true;
            if (!firstChoiceHasCombat)
            {
                error = "First choice offers no combat room.";
                return false;
            }

            // Combat rooms on the lightest and heaviest entry-to-boss
            // paths, by DP from the boss backwards (edges advance
            // exactly one depth, checked above, so deeper nodes are
            // settled before the nodes pointing at them).
            var order = new int[graph.Nodes.Length];
            for (int i = 0; i < order.Length; i++)
                order[i] = i;
            Array.Sort(order, (a, b) =>
                graph.Nodes[b].Depth.CompareTo(graph.Nodes[a].Depth));
            var minCombatFrom = new int[graph.Nodes.Length];
            var maxCombatFrom = new int[graph.Nodes.Length];
            foreach (int id in order)
            {
                RunNode node = graph.Nodes[id];
                int own = node.Kind == RoomKind.Combat ? 1 : 0;
                if (node.Next.Length == 0)
                {
                    minCombatFrom[id] = own;
                    maxCombatFrom[id] = own;
                    continue;
                }
                int minNext = int.MaxValue;
                int maxNext = int.MinValue;
                foreach (int nextId in node.Next)
                {
                    minNext = Math.Min(minNext, minCombatFrom[nextId]);
                    maxNext = Math.Max(maxNext, maxCombatFrom[nextId]);
                }
                minCombatFrom[id] = own + minNext;
                maxCombatFrom[id] = own + maxNext;
            }
            if (minCombatFrom[graph.EntryId] < MinCombatPerPath ||
                maxCombatFrom[graph.EntryId] > MaxCombatPerPath)
            {
                error = "Combat rooms per path range " +
                        minCombatFrom[graph.EntryId] + "-" +
                        maxCombatFrom[graph.EntryId] + ", outside " +
                        MinCombatPerPath + "-" + MaxCombatPerPath + ".";
                return false;
            }

            if (!AllReachable(graph, graph.EntryId, forward: true))
            {
                error = "Some room is unreachable from the entry.";
                return false;
            }
            if (!AllReachable(graph, graph.BossId, forward: false))
            {
                error = "Some room cannot reach the boss.";
                return false;
            }
            if (!ExistsPathAvoiding(graph, RoomKind.Elite))
            {
                error = "Elite room is mandatory.";
                return false;
            }
            if (!ExistsPathAvoiding(graph, RoomKind.Rest))
            {
                error = "Rest room is mandatory.";
                return false;
            }
            if (!ExistsPathAvoiding(graph, RoomKind.Elite, RoomKind.Rest))
            {
                error = "No path avoids both elite and rest.";
                return false;
            }

            error = null;
            return true;
        }

        private static bool AllReachable(RunGraph graph, int startId, bool forward)
        {
            var visited = new HashSet<int>();
            var stack = new Stack<int>();
            stack.Push(startId);
            while (stack.Count > 0)
            {
                int id = stack.Pop();
                if (!visited.Add(id))
                    continue;
                if (forward)
                {
                    foreach (int nextId in graph.Nodes[id].Next)
                        stack.Push(nextId);
                }
                else
                {
                    foreach (RunNode node in graph.Nodes)
                        foreach (int nextId in node.Next)
                            if (nextId == id)
                                stack.Push(node.Id);
                }
            }
            return visited.Count == graph.Nodes.Length;
        }

        private static bool ExistsPathAvoiding(RunGraph graph, params RoomKind[] banned)
        {
            var bannedSet = new HashSet<RoomKind>(banned);
            if (bannedSet.Contains(graph.Nodes[graph.EntryId].Kind))
                return false;
            var visited = new HashSet<int>();
            var stack = new Stack<int>();
            stack.Push(graph.EntryId);
            while (stack.Count > 0)
            {
                int id = stack.Pop();
                if (!visited.Add(id))
                    continue;
                if (id == graph.BossId)
                    return true;
                foreach (int nextId in graph.Nodes[id].Next)
                    if (!bannedSet.Contains(graph.Nodes[nextId].Kind))
                        stack.Push(nextId);
            }
            return false;
        }
    }
}
