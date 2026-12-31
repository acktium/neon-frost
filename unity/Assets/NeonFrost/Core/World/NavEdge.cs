namespace NeonFrost.Core.World
{
    /// <summary>Beschreibt einen Schritt im Wegenetz: wohin und was er kostet.</summary>
    internal readonly struct NavEdge
    {
        public readonly int Node;
        public readonly float Cost;

        public NavEdge(int node, float cost)
        {
            Node = node;
            Cost = cost;
        }
    }
}
