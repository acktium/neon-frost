using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Beantwortet, ob zwischen zwei Orten etwas Undurchsichtiges steht. Nur Lesefunktion.</summary>
    internal static class LineOfSight
    {
        // Zwei Kachelgrenzen auf einmal: Der Strahl geht genau durch eine Ecke und berührt die Nachbarn nur.
        private const float CornerTolerance = 1e-5f;

        /// <summary>
        /// Freie Sicht von a nach b? Fenster sind durchsichtig, geschlossene Türen nicht. Die Antwort gilt in beide
        /// Richtungen: Wer sieht, wird gesehen.
        /// </summary>
        /// <param name="ignoresProps">Nur Wände und Türen zählen, für Explosionen: Ein Regal hält keine Druckwelle auf.</param>
        public static bool IsClear(FloorState floor, Vec2 a, Vec2 b, bool ignoresProps = false)
        {
            return IsClear(floor, a, b, ignoresProps, isGlassSolid: false);
        }

        /// <summary>
        /// Kommt eine Hand von a nach b? Wände, Fenster und geschlossene Türen halten sie auf, Möbel nicht: Über sie greift man
        /// hinweg.
        /// </summary>
        public static bool IsInArmsReach(FloorState floor, Vec2 a, Vec2 b)
        {
            return IsClear(floor, a, b, ignoresProps: true, isGlassSolid: true);
        }

        private static bool IsClear(FloorState floor, Vec2 a, Vec2 b, bool ignoresProps, bool isGlassSolid)
        {
            TileMap map = floor.Map;
            Vec2 way = b - a;
            int x = map.ToTile(a.X);
            int y = map.ToTile(a.Y);
            int endX = map.ToTile(b.X);
            int endY = map.ToTile(b.Y);
            int stepX = way.X >= 0f ? 1 : -1;
            int stepY = way.Y >= 0f ? 1 : -1;
            float perTileX = way.X == 0f ? float.MaxValue : map.TileSize / MathF.Abs(way.X);
            float perTileY = way.Y == 0f ? float.MaxValue : map.TileSize / MathF.Abs(way.Y);
            float nextX = way.X == 0f ? float.MaxValue : BorderDistance(a.X, x, stepX, map.TileSize) / MathF.Abs(way.X);
            float nextY = way.Y == 0f ? float.MaxValue : BorderDistance(a.Y, y, stepY, map.TileSize) / MathF.Abs(way.Y);

            // Höchstens so viele Kacheln liegen auf der Strecke; so endet die Suche auch bei Rundungsfehlern.
            int count = System.Math.Abs(endX - x) + System.Math.Abs(endY - y);
            for (int i = 0; i <= count; i++)
            {
                if (floor.Map.At(x, y).BlocksSight || isGlassSolid && floor.Map.IsSolid(x, y)
                    || !ignoresProps && IsPropInTheWay(floor, x, y, a, b))
                {
                    return false;
                }

                if (System.MathF.Abs(nextX - nextY) <= CornerTolerance)
                {
                    x += stepX;
                    y += stepY;
                    nextX += perTileX;
                    nextY += perTileY;
                    i++;
                }
                else if (nextX < nextY)
                {
                    x += stepX;
                    nextX += perTileX;
                }
                else
                {
                    y += stepY;
                    nextY += perTileY;
                }
            }

            return true;
        }

        private static float BorderDistance(float pos, int tile, int step, int tileSize)
        {
            return step > 0 ? (tile + 1) * tileSize - pos : pos - tile * tileSize;
        }

        private static bool IsPropInTheWay(FloorState floor, int x, int y, Vec2 a, Vec2 b)
        {
            IReadOnlyList<Prop> props = floor.PropGrid.At(x, y);
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i].HasBody && props[i].Def.BlocksSight && Geometry.SegmentHitsRect(a, b, props[i].Body, out _))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
