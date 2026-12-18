namespace BulletCrypt.Core
{
    /// <summary>Kind of room in a run graph. Plain data, no engine types.</summary>
    public enum RoomKind
    {
        Entry,
        Combat,
        Chest,
        Shop,
        Rest,
        Elite,
        Boss,
    }

    /// <summary>
    /// One room in a <see cref="RunGraph"/>. <see cref="Id"/> is also the
    /// index into <see cref="RunGraph.Nodes"/>. Edges in <see cref="Next"/>
    /// always advance exactly one <see cref="Depth"/>, so the graph is a DAG
    /// by construction and unchosen branches are lost (no way back).
    /// </summary>
    public sealed class RunNode
    {
        public int Id { get; set; }
        public RoomKind Kind { get; set; }
        public int Depth { get; set; }

        /// <summary>Ids of the rooms reachable from this one. Empty only for the boss.</summary>
        public int[] Next { get; set; }

        /// <summary>Hand-made room template variant for this kind (combat 0-5, elite 0-1, else 0).</summary>
        public int TemplateIndex { get; set; }

        /// <summary>Enemy budget for the room. Safe rooms (entry, shop, rest) are 0; the boss is 1.</summary>
        public int EnemyBudget { get; set; }
    }
}
