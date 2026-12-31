using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Umklammert das eine Ziel, das der Fernhack jetzt träfe, und nennt Kosten und Speicher; reicht der Speicher nicht, ist
    /// beides rot. Steht dort schon die Aktionszeile, bleibt nur die Klammer.
    /// </summary>
    public sealed class HackBracket
    {
        private const float BodyRisePx = 24f;
        private const float OtherRadiusPx = 24f;
        private const float LabelHeight = 20f;

        private readonly UiTexts _texts;

        public HackBracket(UiTexts texts)
        {
            _texts = texts;
        }

        public void Paint(List<UiItem> ui, ViewPlan view, in HudInput input, HudBlockers blockers)
        {
            foreach (Player player in input.Floor.Players)
            {
                AbilityState ability = player.Ability;
                bool isShown = view.Brother == ViewPlan.BothBrothers || view.Brother == (int)player.Brother;
                if (!isShown || player.IsDowned || ability.HackTargetId == 0 || !HudLayout.IsVisible(view, ability.HackPos))
                {
                    continue;
                }

                Actor actor = input.Floor.FindActor(ability.HackTargetId);
                float half = MathF.Max(26f, (actor == null ? OtherRadiusPx : actor.Radius) + 15f) * view.Zoom;
                var center = view.WorldToLogical(new Vec2(ability.HackPos.X, ability.HackPos.Y - BodyRisePx));
                RectF box = RectF.FromCenter(center, half * 2f, half * 2.36f);
                bool canPay = ability.HackCost <= ability.Memory;
                Rgba color = canPay ? new Rgba(220, 90, 255) : HudStyle.Danger;
                PaintCorners(ui, view, blockers, box, color);
                if (Preview.Interaction(input.Session, player).TargetId == 0)
                {
                    PaintCost(ui, view, blockers, box, ability, canPay ? HudStyle.Text : HudStyle.Danger);
                }
            }
        }

        private static void PaintCorners(List<UiItem> ui, ViewPlan view, HudBlockers blockers, RectF box, Rgba color)
        {
            const float thick = 3f;
            float arm = MathUtil.Clamp(box.Width * 0.21f, 10f, 20f);
            for (int i = 0; i < 4; i++)
            {
                bool isLeft = (i & 1) == 0;
                bool isTop = (i & 2) == 0;
                float x = isLeft ? box.Left : box.Right - arm;
                float y = isTop ? box.Top : box.Bottom - thick;
                var across = new RectF(x, y, arm, thick);
                var down = new RectF(isLeft ? box.Left : box.Right - thick, isTop ? box.Top : box.Bottom - arm, thick, arm);
                WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(across, color));
                WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(down, color));
            }
        }

        private void PaintCost(List<UiItem> ui, ViewPlan view, HudBlockers blockers, RectF box, AbilityState ability, Rgba color)
        {
            string text = _texts.Fill("hud.hack_cost", (int)MathF.Ceiling(ability.HackCost), (int)MathF.Floor(ability.Memory));
            float width = TextFit.Width(text, HudStyle.SmallFont) + 12f;
            float left = MathUtil.Clamp(box.Center.X - width * 0.5f, view.LogicalRect.Left + 4f,
                MathF.Max(view.LogicalRect.Left + 4f, view.LogicalRect.Right - width - 4f));
            var above = new RectF(left, box.Top - LabelHeight - 4f, width, LabelHeight);
            var below = new RectF(left, box.Bottom + 4f, width, LabelHeight);
            RectF place = above.Top < view.LogicalRect.Top + HudStyle.Margin || blockers.IsCovered(above) ? below : above;
            WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(place, HudStyle.Panel));
            WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Text(place, text, HudStyle.SmallFont, color, UiAlign.Center));
        }
    }
}
