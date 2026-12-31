using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Beschreibt, woran eine Kugel zuerst anstößt.</summary>
    internal readonly struct WorldHit
    {
        /// <summary>Anteil der Strecke bis zum Kontakt, 0 bis 1.</summary>
        public readonly float T;

        public readonly Vec2 Pos;

        /// <summary>Richtung weg von der getroffenen Fläche, Länge 1; für Abpraller.</summary>
        public readonly Vec2 Normal;

        /// <summary>Getroffenes Prop; null, wenn es eine Kachel ist.</summary>
        public readonly Prop Prop;

        public readonly int TileX;
        public readonly int TileY;

        public WorldHit(float t, Vec2 pos, Vec2 normal, Prop prop, int tileX, int tileY)
        {
            T = t;
            Pos = pos;
            Normal = normal;
            Prop = prop;
            TileX = tileX;
            TileY = tileY;
        }
    }

    /// <summary>
    /// Beantwortet alle Fragen nach festen Dingen: Kacheln und Prop-Körper. Nur Lesefunktionen; Spiel, Bot und LevelChecker
    /// benutzen dieselben.
    /// </summary>
    internal static class Collision
    {
        /// <summary>So tief darf ein Kreis ragen und gilt noch als frei: Rundung an Wänden weit weg vom Ursprung.</summary>
        public const float TolerancePx = 0.01f;

        /// <summary>
        /// Wie tief ein Kreis in feste Dinge ragt, in Pixeln; 0 heißt frei. Fliegende stoßen nicht an Props.
        /// </summary>
        public static float Depth(FloorState floor, Vec2 center, float radius, bool isFlying)
        {
            return Depth(floor, center, radius, isFlying, out _);
        }

        /// <summary>Wie Depth; push ist der kürzeste Weg aus dem Ding, in dem der Kreis am tiefsten steckt.</summary>
        public static float Depth(FloorState floor, Vec2 center, float radius, bool isFlying, out Vec2 push)
        {
            TileMap map = floor.Map;
            push = Vec2.Zero;
            float depth = 0f;
            int right = map.ToTile(center.X + radius);
            int bottom = map.ToTile(center.Y + radius);
            for (int y = map.ToTile(center.Y - radius); y <= bottom; y++)
            {
                for (int x = map.ToTile(center.X - radius); x <= right; x++)
                {
                    if (map.IsSolid(x, y))
                    {
                        Deepen(map.RectOf(x, y), center, radius, ref depth, ref push);
                    }

                    if (!isFlying)
                    {
                        DeepenByProps(floor.PropGrid.At(x, y), center, radius, ref depth, ref push);
                    }
                }
            }

            return depth;
        }

        /// <summary>Hat ein Kreis hier Platz?</summary>
        public static bool IsFree(FloorState floor, Vec2 center, float radius, bool isFlying = false)
        {
            return Depth(floor, center, radius, isFlying) <= TolerancePx;
        }

        /// <summary>
        /// Frühester Kontakt eines Geschosses mit Kachel oder Prop auf der Strecke; falsch, wenn sie frei ist.
        /// Geprüft wird die Mitte des Geschosses, damit Kugeln durch schmale Türen passen.
        /// </summary>
        public static bool FindBulletHit(FloorState floor, Vec2 from, Vec2 to, out WorldHit hit)
        {
            hit = new WorldHit(float.MaxValue, to, Vec2.Zero, null, 0, 0);
            TileMap map = floor.Map;
            int left = map.ToTile(MathF.Min(from.X, to.X));
            int right = map.ToTile(MathF.Max(from.X, to.X));
            int bottom = map.ToTile(MathF.Max(from.Y, to.Y));
            for (int y = map.ToTile(MathF.Min(from.Y, to.Y)); y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    if (map.IsSolid(x, y) && Geometry.SegmentHitsRect(from, to, map.RectOf(x, y), out float t) && t < hit.T)
                    {
                        hit = Contact(from, to, t, map.RectOf(x, y), null, x, y);
                    }

                    FindPropHit(floor.PropGrid.At(x, y), from, to, ref hit);
                }
            }

            return hit.T <= 1f;
        }

        private static void FindPropHit(IReadOnlyList<Prop> props, Vec2 from, Vec2 to, ref WorldHit hit)
        {
            for (int i = 0; i < props.Count; i++)
            {
                Prop prop = props[i];
                if (prop.HasBody && prop.Def.BlocksBullets && Geometry.SegmentHitsRect(from, to, prop.Body, out float t) && t < hit.T)
                {
                    hit = Contact(from, to, t, prop.Body, prop, 0, 0);
                }
            }
        }

        private static WorldHit Contact(Vec2 from, Vec2 to, float t, RectF rect, Prop prop, int tileX, int tileY)
        {
            Vec2 pos = Vec2.Lerp(from, to, t);
            return new WorldHit(t, pos, NormalAt(rect, pos), prop, tileX, tileY);
        }

        private static Vec2 NormalAt(RectF rect, Vec2 pos)
        {
            float left = MathF.Abs(pos.X - rect.Left);
            float right = MathF.Abs(pos.X - rect.Right);
            float top = MathF.Abs(pos.Y - rect.Top);
            float bottom = MathF.Abs(pos.Y - rect.Bottom);
            float nearest = MathF.Min(MathF.Min(left, right), MathF.Min(top, bottom));
            if (nearest == left)
            {
                return new Vec2(-1f, 0f);
            }

            if (nearest == right)
            {
                return new Vec2(1f, 0f);
            }

            return nearest == top ? new Vec2(0f, -1f) : new Vec2(0f, 1f);
        }

        private static void DeepenByProps(IReadOnlyList<Prop> props, Vec2 center, float radius, ref float depth, ref Vec2 push)
        {
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i].HasBody && props[i].Def.BlocksMovement)
                {
                    Deepen(props[i].Body, center, radius, ref depth, ref push);
                }
            }
        }

        private static void Deepen(RectF rect, Vec2 center, float radius, ref float depth, ref Vec2 push)
        {
            if (Geometry.CircleOverlapsRect(center, radius, rect, out Vec2 way) && way.Length > depth)
            {
                depth = way.Length;
                push = way;
            }
        }
    }
}
