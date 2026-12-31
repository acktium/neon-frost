using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Raster unter dem Wegenetz: nummeriert die Knoten, kennt ihre Kachel und merkt sich, welche Kacheln leer sind. Leere
    /// Kacheln brauchen nur den Knoten in der Mitte.
    /// </summary>
    internal sealed class NavGrid
    {
        /// <summary>Knoten je Kachel und Richtung; ungerade, damit einer genau in der Mitte liegt.</summary>
        public const int Fine = 3;

        public const int NodesPerTile = Fine * Fine;
        private const int CenterNode = NodesPerTile / 2;

        private const byte Unknown = 0;
        private const byte Free = 1;
        private const byte Blocked = 2;

        private readonly FloorState floor;
        private readonly TileMap map;
        private readonly float radius;
        private readonly bool isFlying;
        private readonly bool canOpenLocked;
        private readonly byte[] openTiles;

        public NavGrid(FloorState floor, float radius, bool isFlying, bool canOpenLocked)
        {
            this.floor = floor;
            map = floor.Map;
            this.radius = radius;
            this.isFlying = isFlying;
            this.canOpenLocked = canOpenLocked;
            openTiles = new byte[map.Width * map.Height];
        }

        public int TileXOf(int node)
        {
            return node / NodesPerTile % map.Width;
        }

        public int TileYOf(int node)
        {
            return node / NodesPerTile / map.Width;
        }

        /// <summary>Ort eines Knotens im Raster, bevor er einer Kante ausweicht.</summary>
        public Vec2 RasterPos(int node)
        {
            int inTile = node % NodesPerTile;
            float spacing = map.TileSize / (float)Fine;
            return new Vec2(TileXOf(node) * map.TileSize + (inTile % Fine + 0.5f) * spacing,
                TileYOf(node) * map.TileSize + (inTile / Fine + 0.5f) * spacing);
        }

        /// <summary>Nummer des ersten Knotens einer Kachel und wie viele es sind; nicht jeder davon ist begehbar.</summary>
        public int FirstNode(int x, int y, out int count)
        {
            bool isOpen = IsOpenTile(x, y);
            count = isOpen ? 1 : NodesPerTile;
            return (y * map.Width + x) * NodesPerTile + (isOpen ? CenterNode : 0);
        }

        /// <summary>Auf der Kachel hat sich etwas geändert.</summary>
        public void Forget(int tile)
        {
            openTiles[tile] = Unknown;
        }

        /// <summary>Wahr, wenn auf der Kachel nichts steht und der Körper hineinpasst.</summary>
        public bool IsOpenTile(int x, int y)
        {
            int tile = y * map.Width + x;
            if (openTiles[tile] == Unknown)
            {
                openTiles[tile] = radius <= map.TileSize * 0.5f && !SweepTest.IsWall(map, x, y, canOpenLocked)
                    && (isFlying || !HasPropOn(x, y)) ? Free : Blocked;
            }

            return openTiles[tile] == Free;
        }

        private bool HasPropOn(int x, int y)
        {
            IReadOnlyList<Prop> props = floor.PropGrid.At(x, y);
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i].HasBody && props[i].Def.BlocksMovement)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Zwischen zwei leeren Kacheln steht nichts, schräg auch nur, wenn die beiden an der Ecke leer sind. Das spart in
        /// Straßen und Hallen fast jede Prüfung.
        /// </summary>
        public bool IsOpenBetween(int from, int to)
        {
            int x = TileXOf(from);
            int y = TileYOf(from);
            int nextX = TileXOf(to);
            int nextY = TileYOf(to);
            return IsOpenTile(x, y) && IsOpenTile(nextX, nextY) && IsOpenTile(x, nextY) && IsOpenTile(nextX, y);
        }
    }
}
