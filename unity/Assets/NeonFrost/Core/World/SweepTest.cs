using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Prüft für die Wegsuche, ob ein Kreis an einem Ort oder auf einer ganzen Strecke Platz hat. Anders als bei der
    /// Bewegung zählen geschlossene Türen als offen, denn wer kommt, öffnet sie.
    /// </summary>
    internal static class SweepTest
    {
        /// <summary>Kachel, durch die auch dann kein Weg führt, wenn alle erlaubten Türen offen sind?</summary>
        public static bool IsWall(TileMap map, int x, int y, bool canOpenLocked)
        {
            var tile = map.At(x, y);
            return tile.IsSolid && tile.Id != TileKeys.Door && !(canOpenLocked && tile.Id == TileKeys.LockedDoor);
        }

        /// <summary>Hat ein Kreis auf der ganzen Strecke Platz? Eine Strecke der Länge 0 prüft einen Ort.</summary>
        public static bool IsClear(FloorState floor, Vec2 from, Vec2 to, float radius, bool isFlying, bool canOpenLocked)
        {
            TileMap map = floor.Map;
            float reach = radius - Collision.TolerancePx;
            int bottom = map.ToTile(MathF.Max(from.Y, to.Y) + reach);
            for (int y = map.ToTile(MathF.Min(from.Y, to.Y) - reach); y <= bottom; y++)
            {
                RowSpan(from, to, y * map.TileSize - reach, (y + 1) * map.TileSize + reach, out float left, out float right);
                int last = map.ToTile(right + reach);
                for (int x = map.ToTile(left - reach); x <= last; x++)
                {
                    if (IsWall(map, x, y, canOpenLocked) && Touches(map.RectOf(x, y), from, to, reach)
                        || !isFlying && TouchesProp(floor.PropGrid.At(x, y), from, to, reach))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Sammelt alles Feste, das einen Körper im Umkreis von reach um einen Ort aufhalten kann.</summary>
        public static void Gather(FloorState floor, Vec2 center, float reach, bool isFlying, bool canOpenLocked, List<RectF> result)
        {
            TileMap map = floor.Map;
            result.Clear();
            int bottom = map.ToTile(center.Y + reach);
            int right = map.ToTile(center.X + reach);
            for (int y = map.ToTile(center.Y - reach); y <= bottom; y++)
            {
                for (int x = map.ToTile(center.X - reach); x <= right; x++)
                {
                    if (IsWall(map, x, y, canOpenLocked))
                    {
                        result.Add(map.RectOf(x, y));
                    }

                    IReadOnlyList<Prop> props = floor.PropGrid.At(x, y);
                    for (int i = 0; i < props.Count && !isFlying; i++)
                    {
                        if (props[i].HasBody && props[i].Def.BlocksMovement)
                        {
                            result.Add(props[i].Body);
                        }
                    }
                }
            }
        }

        /// <summary>Wie oben, aber nur gegen schon gesammelte Rechtecke; für viele kurze Strecken am selben Ort.</summary>
        public static bool IsClear(List<RectF> obstacles, Vec2 from, Vec2 to, float radius)
        {
            float reach = radius - Collision.TolerancePx;
            for (int i = 0; i < obstacles.Count; i++)
            {
                if (Touches(obstacles[i], from, to, reach))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Kürzester Weg aus dem Ding, in dem ein Kreis am tiefsten steckt; null, wenn er frei steht.</summary>
        public static Vec2 PushOut(FloorState floor, Vec2 center, float radius, bool isFlying, bool canOpenLocked)
        {
            TileMap map = floor.Map;
            Vec2 deepest = Vec2.Zero;
            int bottom = map.ToTile(center.Y + radius);
            int right = map.ToTile(center.X + radius);
            for (int y = map.ToTile(center.Y - radius); y <= bottom; y++)
            {
                for (int x = map.ToTile(center.X - radius); x <= right; x++)
                {
                    if (IsWall(map, x, y, canOpenLocked))
                    {
                        Deepen(map.RectOf(x, y), center, radius, ref deepest);
                    }

                    IReadOnlyList<Prop> props = floor.PropGrid.At(x, y);
                    for (int i = 0; i < props.Count && !isFlying; i++)
                    {
                        if (props[i].HasBody && props[i].Def.BlocksMovement)
                        {
                            Deepen(props[i].Body, center, radius, ref deepest);
                        }
                    }
                }
            }

            return deepest;
        }

        private static void Deepen(RectF rect, Vec2 center, float radius, ref Vec2 deepest)
        {
            if (Geometry.CircleOverlapsRect(center, radius, rect, out Vec2 push) && push.LengthSquared > deepest.LengthSquared)
            {
                deepest = push;
            }
        }

        /// <summary>Von wo bis wo die Strecke in einem waagrechten Streifen verläuft; das spart bei schrägen Wegen fast alles.</summary>
        private static void RowSpan(Vec2 from, Vec2 to, float top, float bottom, out float left, out float right)
        {
            float start = 0f;
            float end = 1f;
            float height = to.Y - from.Y;
            if (height != 0f)
            {
                float a = MathUtil.Clamp01((top - from.Y) / height);
                float b = MathUtil.Clamp01((bottom - from.Y) / height);
                start = MathF.Min(a, b);
                end = MathF.Max(a, b);
            }

            float first = MathUtil.Lerp(from.X, to.X, start);
            float second = MathUtil.Lerp(from.X, to.X, end);
            left = MathF.Min(first, second);
            right = MathF.Max(first, second);
        }

        private static bool TouchesProp(IReadOnlyList<Prop> props, Vec2 from, Vec2 to, float reach)
        {
            for (int i = 0; i < props.Count; i++)
            {
                if (props[i].HasBody && props[i].Def.BlocksMovement && Touches(props[i].Body, from, to, reach))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Touches(RectF rect, Vec2 from, Vec2 to, float reach)
        {
            bool isFar = MathF.Max(from.X, to.X) <= rect.Left - reach || MathF.Min(from.X, to.X) >= rect.Right + reach
                || MathF.Max(from.Y, to.Y) <= rect.Top - reach || MathF.Min(from.Y, to.Y) >= rect.Bottom + reach;
            if (isFar || !Geometry.SegmentHitsRect(from, to, rect.Inflate(reach), out _))
            {
                return false;
            }

            // Das aufgeblasene Rechteck hat eckige Ecken, der Kreis nicht: Dort entscheidet der wahre Abstand.
            return Geometry.SegmentHitsRect(from, to, rect, out _)
                || Vec2.Distance(rect.ClosestPoint(from), from) < reach
                || Vec2.Distance(rect.ClosestPoint(to), to) < reach
                || Geometry.DistanceToSegment(new Vec2(rect.Left, rect.Top), from, to) < reach
                || Geometry.DistanceToSegment(new Vec2(rect.Right, rect.Top), from, to) < reach
                || Geometry.DistanceToSegment(new Vec2(rect.Left, rect.Bottom), from, to) < reach
                || Geometry.DistanceToSegment(new Vec2(rect.Right, rect.Bottom), from, to) < reach;
        }
    }
}
