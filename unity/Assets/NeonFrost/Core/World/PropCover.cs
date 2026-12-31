using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Beantwortet, ob ein Ding (Auto, Tresen, Kiste) einen Bruder vor Blicken deckt: Hohe Deckung verbirgt immer, niedrige
    /// nur Geduckte. Ganz nah sieht man ums Eck, und wer gerade geschossen oder geschlagen hat, ist verraten. Nur Lesefunktionen.
    /// </summary>
    internal static class PropCover
    {
        // Rand um den Körper: Ein Blick, der ihn nur streift, ist auch verdeckt.
        private const float PadPx = 2f;

        // Trifft die Blicklinie den Körper erst an ihren Enden, steht jemand daneben oder darin, nicht dahinter.
        private const float FirstShare = 0.03f;
        private const float LastShare = 0.97f;

        /// <summary>Ist dieser Bruder von diesem Ort aus hinter Deckung unsichtbar?</summary>
        public static bool Hides(FloorContext c, Vec2 observer, Player player, Prop ignored = null)
        {
            StealthTuning stealth = c.Tuning.Stealth;
            if (player.Motion.CoverRevealLeft > 0f || Vec2.Distance(observer, player.Pos) < stealth.CoverClosePx)
            {
                return false;
            }

            CoverKind cover = Between(c, observer, player.Pos, ignored);
            return cover == CoverKind.High || cover == CoverKind.Low && player.Motion.IsSneaking;
        }

        /// <summary>Zeitfaktor bis zur Erkennung: Wer hinter niedriger Deckung steht, ist nur schlechter zu erkennen.</summary>
        public static float DetectFactor(FloorContext c, Vec2 observer, Player player)
        {
            return !player.Motion.IsSneaking && Between(c, observer, player.Pos, null) == CoverKind.Low
                ? c.Tuning.Stealth.CoverStandDetectFactor : 1f;
        }

        /// <summary>Beste Deckung dicht vor hidden auf der Blicklinie von observer.</summary>
        private static CoverKind Between(FloorContext c, Vec2 observer, Vec2 hidden, Prop ignored)
        {
            float near = c.Tuning.Stealth.CoverNearPx;
            CoverKind best = CoverKind.None;
            int lastX = c.Map.ToTile(hidden.X + near);
            int lastY = c.Map.ToTile(hidden.Y + near);
            for (int y = c.Map.ToTile(hidden.Y - near); y <= lastY; y++)
            {
                for (int x = c.Map.ToTile(hidden.X - near); x <= lastX; x++)
                {
                    IReadOnlyList<Prop> props = c.Floor.PropGrid.At(x, y);
                    for (int i = 0; i < props.Count; i++)
                    {
                        Prop prop = props[i];
                        if (prop != ignored && prop.Def.Cover > best && prop.HasBody && Covers(prop.Body, observer, hidden, near))
                        {
                            best = prop.Def.Cover;
                        }
                    }
                }
            }

            return best;
        }

        private static bool Covers(RectF body, Vec2 observer, Vec2 hidden, float near)
        {
            return Vec2.Distance(body.ClosestPoint(hidden), hidden) <= near
                && Geometry.SegmentHitsRect(observer, hidden, body.Inflate(PadPx), out float share)
                && share > FirstShare && share < LastShare;
        }
    }
}
