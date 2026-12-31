using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Zeigt im Bildmodus "Nie geteilt", warum ein Bruder nicht weiterkommt: ein kleiner Pfeil in seiner Farbe zum anderen.
    /// </summary>
    public sealed class LeashArrow
    {
        private const float DistancePx = 58f;
        private const float BodyRisePx = 22f;
        private const float DotPx = 6f;

        private readonly HudTuning _tuning;
        private readonly float[] _left = new float[DeviceSeats.BrotherCount];

        public LeashArrow(HudTuning tuning)
        {
            _tuning = tuning;
        }

        public void Clear()
        {
            _left[0] = 0f;
            _left[1] = 0f;
        }

        public void Read(in SimEvent simEvent, FloorState floor)
        {
            if (simEvent.Kind == SimEventKind.HeldBack && floor.FindActor(simEvent.SourceId) is Player player)
            {
                _left[(int)player.Brother] = _tuning.HeldBackSeconds;
            }
        }

        public void Update(float deltaSeconds)
        {
            _left[0] -= deltaSeconds;
            _left[1] -= deltaSeconds;
        }

        public void Paint(List<UiItem> ui, ViewPlan view, FloorState floor, HudBlockers blockers)
        {
            foreach (Player player in floor.Players)
            {
                Player other = floor.PlayerOf(player.Brother == BrotherId.Big ? BrotherId.Small : BrotherId.Big);
                if (_left[(int)player.Brother] <= 0f || other == null)
                {
                    continue;
                }

                Vec2 way = (other.Pos - player.Pos).Normalized;
                Vec2 tip = new Vec2(player.Pos.X, player.Pos.Y - BodyRisePx) + way * DistancePx;
                Rgba color = HudStyle.OfBrother((int)player.Brother);

                // Drei Punkte je Schenkel ergeben eine Pfeilspitze; gedrehte Flächen kennt das HUD nicht.
                for (int i = 0; i < 3; i++)
                {
                    Vec2 back = tip - way * (i * DotPx);
                    Dot(ui, view, blockers, back + way.Perpendicular * (i * DotPx), color);
                    Dot(ui, view, blockers, back - way.Perpendicular * (i * DotPx), color);
                }
            }
        }

        private static void Dot(List<UiItem> ui, ViewPlan view, HudBlockers blockers, Vec2 world, Rgba color)
        {
            RectF rect = RectF.FromCenter(view.WorldToLogical(world), DotPx * view.Zoom, DotPx * view.Zoom);
            WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(rect, color));
        }
    }
}
