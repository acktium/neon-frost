using System;

namespace NeonFrost.Core.Math
{
    /// <summary>Beantwortet Schnittfragen zwischen Kreisen, Rechtecken, Strecken und Kegeln.</summary>
    public static class Geometry
    {
        /// <summary>Wahr, wenn der Kreis in das Rechteck hineinragt; bloßes Berühren zählt nicht.</summary>
        public static bool CircleOverlapsRect(Vec2 center, float radius, RectF rect)
        {
            return Vec2.DistanceSquared(center, rect.ClosestPoint(center)) < radius * radius || rect.Contains(center);
        }

        /// <summary>Wie CircleOverlapsRect; push ist der kürzeste Weg, der den Kreis aus dem Rechteck schiebt.</summary>
        public static bool CircleOverlapsRect(Vec2 center, float radius, RectF rect, out Vec2 push)
        {
            push = Vec2.Zero;
            if (!CircleOverlapsRect(center, radius, rect))
            {
                return false;
            }

            Vec2 away = center - rect.ClosestPoint(center);
            float distance = away.Length;
            if (distance > 0f)
            {
                push = away * ((radius - distance) / distance);
                return true;
            }

            // Der Mittelpunkt liegt im Rechteck: zur nächsten Kante hinaus.
            float left = center.X - rect.Left;
            float right = rect.Right - center.X;
            float top = center.Y - rect.Top;
            float bottom = rect.Bottom - center.Y;
            float nearest = MathF.Min(MathF.Min(left, right), MathF.Min(top, bottom));
            if (nearest == left)
            {
                push = new Vec2(-left - radius, 0f);
            }
            else if (nearest == right)
            {
                push = new Vec2(right + radius, 0f);
            }
            else if (nearest == top)
            {
                push = new Vec2(0f, -top - radius);
            }
            else
            {
                push = new Vec2(0f, bottom + radius);
            }

            return true;
        }

        public static bool CirclesOverlap(Vec2 a, float radiusA, Vec2 b, float radiusB)
        {
            float reach = radiusA + radiusB;
            return Vec2.DistanceSquared(a, b) < reach * reach;
        }

        /// <summary>
        /// Trifft die Strecke von from nach to das Rechteck? t ist der früheste Kontakt als Anteil der Strecke (0 bis 1);
        /// ein Start im Rechteck ergibt 0.
        /// </summary>
        public static bool SegmentHitsRect(Vec2 from, Vec2 to, RectF rect, out float t)
        {
            float enter = 0f;
            float exit = 1f;
            t = 0f;
            if (!ClipAxis(from.X, to.X - from.X, rect.Left, rect.Right, ref enter, ref exit)
                || !ClipAxis(from.Y, to.Y - from.Y, rect.Top, rect.Bottom, ref enter, ref exit))
            {
                return false;
            }

            t = enter;
            return true;
        }

        /// <summary>Trifft die Strecke den Kreis? t ist der früheste Kontakt (0 bis 1); ein Start im Kreis ergibt 0.</summary>
        public static bool SegmentHitsCircle(Vec2 from, Vec2 to, Vec2 center, float radius, out float t)
        {
            t = 0f;
            Vec2 path = to - from;
            Vec2 offset = from - center;
            float c = offset.LengthSquared - radius * radius;
            if (c <= 0f)
            {
                return true;
            }

            float a = path.LengthSquared;
            float b = Vec2.Dot(offset, path);
            if (a <= 0f || b >= 0f)
            {
                return false;
            }

            float discriminant = b * b - a * c;
            if (discriminant < 0f)
            {
                return false;
            }

            float hit = (-b - MathF.Sqrt(discriminant)) / a;
            if (hit > 1f)
            {
                return false;
            }

            t = MathF.Max(hit, 0f);
            return true;
        }

        /// <summary>
        /// Liegt point im Kegel ab apex in Richtung direction? halfAngle ist der halbe Öffnungswinkel in Bogenmaß.
        /// Die Spitze selbst gehört dazu.
        /// </summary>
        public static bool PointInCone(Vec2 apex, Vec2 direction, float halfAngle, float range, Vec2 point)
        {
            Vec2 offset = point - apex;
            float distanceSquared = offset.LengthSquared;
            if (distanceSquared > range * range)
            {
                return false;
            }

            if (distanceSquared <= 0f)
            {
                return true;
            }

            float angle = MathF.Atan2(MathF.Abs(Vec2.Cross(direction, offset)), Vec2.Dot(direction, offset));
            return angle <= halfAngle;
        }

        private static bool ClipAxis(float start, float delta, float min, float max, ref float enter, ref float exit)
        {
            if (delta == 0f)
            {
                return start >= min && start <= max;
            }

            float near = (min - start) / delta;
            float far = (max - start) / delta;
            if (near > far)
            {
                float swap = near;
                near = far;
                far = swap;
            }

            enter = MathF.Max(enter, near);
            exit = MathF.Min(exit, far);
            return enter <= exit;
        }

        /// <summary>Kleinster Abstand eines Punktes zur Strecke von from nach to.</summary>
        public static float DistanceToSegment(Vec2 point, Vec2 from, Vec2 to)
        {
            Vec2 along = to - from;
            float lengthSquared = along.LengthSquared;
            float t = lengthSquared > 0f ? MathUtil.Clamp01(Vec2.Dot(point - from, along) / lengthSquared) : 0f;
            return Vec2.Distance(point, from + along * t);
        }

        /// <summary>
        /// Berührt der Kreis den Sektor? Der Sektor beginnt an apex, zeigt nach direction (Länge 1), öffnet sich um halfAngle
        /// nach jeder Seite (Bogenmaß) und reicht range weit.
        /// </summary>
        public static bool CircleOverlapsSector(Vec2 center, float radius, Vec2 apex, Vec2 direction, float halfAngle, float range)
        {
            Vec2 offset = center - apex;
            float distance = offset.Length;
            if (distance > range + radius)
            {
                return false;
            }

            if (distance <= radius || halfAngle >= MathUtil.Pi
                || MathF.Abs(MathUtil.WrapAngle(offset.Angle - direction.Angle)) <= halfAngle)
            {
                return true;
            }

            return DistanceToSegment(center, apex, apex + direction.Rotate(halfAngle) * range) <= radius
                || DistanceToSegment(center, apex, apex + direction.Rotate(-halfAngle) * range) <= radius;
        }
    }
}
