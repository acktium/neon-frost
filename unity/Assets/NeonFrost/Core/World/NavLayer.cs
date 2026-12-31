using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Wegenetz für einen Körperradius. Leere Kacheln haben einen Knoten in der Mitte; wo Möbel stehen, liegt ein feines
    /// Raster, damit auch der Weg zwischen Barhocker und Tresen gefunden wird. Gerechnet wird nur, was eine Suche
    /// braucht. Verriegelte Türen sind Wände, außer im Netz derer, die sie öffnen dürfen: Sonst führte ein Weg für alle
    /// anderen über die Ecke der Tür, und sie blieben daran hängen.
    /// </summary>
    internal sealed class NavLayer
    {
        private const int Fine = NavGrid.Fine;
        private const int NodesPerTile = NavGrid.NodesPerTile;
        private const int None = -1;

        private const byte Unknown = 0;
        private const byte Free = 1;
        private const byte Blocked = 2;

        // Wer weniger Luft neben sich hat, streift Kanten; solche Plätze kosten einen kleinen Umweg.
        private const float ComfortPx = 8f;
        private const float TightCostFactor = 0.35f;

        // Kein Schritt zwischen zwei Knoten ist länger.
        private const float LongestStepTiles = 1.9f;

        // So weit wirkt ein Hindernis auf Knoten und Schritte; auch große Körper reichen nicht weiter.
        private const int ForgetTiles = 3;

        // So oft und so weit darf ein Knoten von einer Kante wegrücken.
        private const int MaxShifts = 4;
        private const float MaxShiftPx = 16f;

        // Nur zwischen nahen Knoten lohnt der Versuch, um eine Ecke zu biegen.
        private const float MaxBendPx = 40f;

        private static readonly IReadOnlyList<int> StepX = new[] { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly IReadOnlyList<int> StepY = new[] { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly FloorState floor;
        private readonly TileMap map;
        private readonly NavGrid grid;
        private readonly byte[] nodeStates;
        private readonly bool[] tight;
        private readonly Vec2[] positions;
        private readonly NavEdge[][] edges;
        private readonly List<RectF> near = new List<RectF>();
        private int gatheredFor = None;
        private readonly List<NavEdge> found = new List<NavEdge>();

        public NavLayer(FloorState floor, float radius, bool isFlying, bool canOpenLocked)
        {
            this.floor = floor;
            map = floor.Map;
            Radius = radius;
            IsFlying = isFlying;
            CanOpenLocked = canOpenLocked;
            grid = new NavGrid(floor, radius, isFlying, canOpenLocked);
            NodeCount = map.Width * map.Height * NodesPerTile;
            nodeStates = new byte[NodeCount];
            tight = new bool[NodeCount];
            positions = new Vec2[NodeCount];
            edges = new NavEdge[NodeCount][];
        }

        public float Radius { get; }
        public bool IsFlying { get; }
        public bool CanOpenLocked { get; }
        public int NodeCount { get; }

        /// <summary>Nummer des ersten Knotens einer Kachel und wie viele es sind; nicht jeder davon ist begehbar.</summary>
        public int FirstNode(int x, int y, out int count)
        {
            return grid.FirstNode(x, y, out count);
        }

        public int TileXOf(int node)
        {
            return grid.TileXOf(node);
        }

        public int TileYOf(int node)
        {
            return grid.TileYOf(node);
        }

        /// <summary>Ort eines begehbaren Knotens; steht erst fest, wenn IsFree danach gefragt wurde.</summary>
        public Vec2 PosOf(int node)
        {
            return positions[node];
        }

        /// <summary>Kann hier jemand mit diesem Radius stehen?</summary>
        public bool IsFree(int node)
        {
            if (nodeStates[node] == Unknown)
            {
                bool isFree = !SweepTest.IsWall(map, grid.TileXOf(node), grid.TileYOf(node), CanOpenLocked) && TryPlace(node);
                nodeStates[node] = isFree ? Free : Blocked;
                tight[node] = isFree && !Fits(positions[node], Radius + ComfortPx);
            }

            return nodeStates[node] == Free;
        }

        /// <summary>
        /// Kommt man von einem Knoten zu einem benachbarten? Um eine Ecke herum mit einem Zwischenpunkt; auf gerader Strecke
        /// ist via die Mitte.
        /// </summary>
        public bool TryLink(int from, int to, out Vec2 via)
        {
            gatheredFor = None;
            return TryLinkNear(from, to, out via);
        }

        /// <summary>Vergisst alles, was von einer Kachel abhängt, an der sich etwas geändert hat.</summary>
        public void Forget(int tileX, int tileY)
        {
            for (int y = System.Math.Max(0, tileY - ForgetTiles); y <= System.Math.Min(map.Height - 1, tileY + ForgetTiles); y++)
            {
                for (int x = System.Math.Max(0, tileX - ForgetTiles); x <= System.Math.Min(map.Width - 1, tileX + ForgetTiles); x++)
                {
                    int tile = y * map.Width + x;
                    grid.Forget(tile);
                    System.Array.Clear(nodeStates, tile * NodesPerTile, NodesPerTile);
                    System.Array.Clear(edges, tile * NodesPerTile, NodesPerTile);
                }
            }
        }

        private bool TryLinkNear(int from, int to, out Vec2 via)
        {
            Vec2 start = positions[from];
            Vec2 end = positions[to];
            via = (start + end) * 0.5f;
            if (grid.IsOpenBetween(from, to))
            {
                return true;
            }

            GatherAround(from);
            if (IsClear(start, end))
            {
                return true;
            }

            if (Vec2.Distance(start, end) > MaxBendPx)
            {
                return false;
            }

            // Wände und Möbel stehen achsenparallel: Fast jede enge Ecke lässt sich mit einem rechten Winkel nehmen.
            Vec2 acrossFirst = new Vec2(end.X, start.Y);
            Vec2 downFirst = new Vec2(start.X, end.Y);
            Vec2 pushed = via + SweepTest.PushOut(floor, via, Radius, IsFlying, CanOpenLocked);
            return IsBend(start, acrossFirst, end, ref via) || IsBend(start, downFirst, end, ref via)
                || IsBend(start, pushed, end, ref via);
        }

        private bool IsBend(Vec2 start, Vec2 corner, Vec2 end, ref Vec2 via)
        {
            if (!IsClear(start, corner) || !IsClear(corner, end))
            {
                return false;
            }

            via = corner;
            return true;
        }

        /// <summary>
        /// Rechnet das ganze Netz auf einmal aus, statt es während der ersten Suchen wachsen zu lassen. Es kommt dasselbe heraus.
        /// </summary>
        public void Complete()
        {
            for (int i = 0; i < map.Width * map.Height; i++)
            {
                int first = grid.FirstNode(i % map.Width, i / map.Width, out int count);
                for (int node = first; node < first + count; node++)
                {
                    if (IsFree(node))
                    {
                        EdgesOf(node);
                    }
                }
            }
        }

        /// <summary>Alle Knoten, zu denen man von hier unmittelbar kommt.</summary>
        public NavEdge[] EdgesOf(int node)
        {
            if (edges[node] == null)
            {
                found.Clear();
                gatheredFor = None;
                if (grid.IsOpenTile(grid.TileXOf(node), grid.TileYOf(node)))
                {
                    AddAroundTile(node);
                }
                else
                {
                    AddAroundNode(node);
                }

                edges[node] = found.ToArray();
            }

            return edges[node];
        }

        /// <summary>
        /// Schiebt einen verstellten Rasterpunkt aus dem Weg. So liegt auch in der engsten Lücke, durch die der Körper gerade
        /// noch passt, ein Knoten, ohne dass das Raster feiner sein muss.
        /// </summary>
        private bool TryPlace(int node)
        {
            Vec2 raster = grid.RasterPos(node);
            Vec2 pos = raster;
            for (int i = 0; i <= MaxShifts; i++)
            {
                if (Fits(pos, Radius))
                {
                    positions[node] = pos;
                    return IsSameGround(map.ToTile(pos.X), map.ToTile(pos.Y), node);
                }

                pos += SweepTest.PushOut(floor, pos, Radius, IsFlying, CanOpenLocked);
                if (Vec2.Distance(pos, raster) > MaxShiftPx)
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>Auf die Nachbarkachel darf ein Punkt rutschen, aber nie in eine Tür hinein oder aus ihr heraus.</summary>
        private bool IsSameGround(int x, int y, int node)
        {
            return x == grid.TileXOf(node) && y == grid.TileYOf(node)
                || !map.IsSolid(x, y) && !map.IsSolid(grid.TileXOf(node), grid.TileYOf(node));
        }

        private void AddAroundTile(int node)
        {
            for (int i = 0; i < StepX.Count; i++)
            {
                int x = grid.TileXOf(node) + StepX[i];
                int y = grid.TileYOf(node) + StepY[i];
                if (!map.Contains(x, y))
                {
                    continue;
                }

                int first = grid.FirstNode(x, y, out int count);
                for (int k = 0; k < count; k++)
                {
                    TryAdd(node, first + k);
                }
            }
        }

        private void AddAroundNode(int node)
        {
            int inTile = node % NodesPerTile;
            int column = grid.TileXOf(node) * Fine + inTile % Fine;
            int row = grid.TileYOf(node) * Fine + inTile / Fine;
            for (int i = 0; i < StepX.Count; i++)
            {
                int x = column + StepX[i];
                int y = row + StepY[i];
                if (x < 0 || y < 0 || !map.Contains(x / Fine, y / Fine))
                {
                    continue;
                }

                int first = grid.FirstNode(x / Fine, y / Fine, out int count);
                TryAdd(node, count == 1 ? first : first + y % Fine * Fine + x % Fine);
            }
        }

        private void TryAdd(int from, int to)
        {
            if (!IsFree(to) || !TryLinkNear(from, to, out Vec2 via))
            {
                return;
            }

            float length = Vec2.Distance(PosOf(from), via) + Vec2.Distance(via, PosOf(to));
            found.Add(new NavEdge(to, length * (tight[to] ? 1f + TightCostFactor : 1f)));
        }

        private bool IsClear(Vec2 from, Vec2 to)
        {
            return SweepTest.IsClear(near, from, to, Radius);
        }

        /// <summary>Weiter als eine Kachel plus zwei Verschiebungen reicht kein Schritt.</summary>
        private void GatherAround(int node)
        {
            if (gatheredFor == node)
            {
                return;
            }

            gatheredFor = node;
            SweepTest.Gather(floor, positions[node], map.TileSize * LongestStepTiles + Radius, IsFlying, CanOpenLocked, near);
        }

        private bool Fits(Vec2 pos, float radius)
        {
            return SweepTest.IsClear(floor, pos, pos, radius, IsFlying, CanOpenLocked);
        }
    }
}
