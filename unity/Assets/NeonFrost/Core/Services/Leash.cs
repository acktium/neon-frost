using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Hält die Brüder im Bildmodus "Nie geteilt" beieinander: Wer sich vom anderen entfernt, wird auf der letzten Strecke
    /// sanft langsamer und bleibt am größten Abstand stehen. Zurück geht es immer ungebremst.
    /// </summary>
    internal static class Leash
    {
        public static Vec2 Limit(FloorContext c, Player player, Vec2 distance)
        {
            Player other = c.Floor.PlayerOf(player.Brother == BrotherId.Big ? BrotherId.Small : BrotherId.Big);
            if (other == null)
            {
                return distance;
            }

            PlayerTuning tuning = c.Tuning.Player;
            Vec2 gap = player.Pos - other.Pos;
            var limited = new Vec2(
                LimitAxis(gap.X, distance.X, tuning.KeepTogetherWidthPx, tuning.KeepTogetherSoftPx),
                LimitAxis(gap.Y, distance.Y, tuning.KeepTogetherHeightPx, tuning.KeepTogetherSoftPx));

            // Erst wenn mehr als die Hälfte des Weges fehlt, spürt man die Leine; dann zeigt das Bild den Grund.
            if (limited.Length < distance.Length * 0.5f)
            {
                c.Emit(new SimEvent(SimEventKind.HeldBack, player.Id, pos: player.Pos));
            }

            return limited;
        }

        private static float LimitAxis(float gap, float step, float max, float soft)
        {
            if (gap * step <= 0f)
            {
                return step;
            }

            float room = MathF.Max(0f, max - MathF.Abs(gap));
            float slowed = MathF.Abs(step) * MathUtil.Clamp01(room / soft);
            return MathF.Sign(step) * MathF.Min(slowed, room);
        }
    }
}
