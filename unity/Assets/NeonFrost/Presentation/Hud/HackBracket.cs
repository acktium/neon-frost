using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Umklammert das eine Ziel, das der gewählte Hack jetzt träfe. Darüber steht, was er dort täte (gelb, wenn es Alarm oder
    /// Lärm gibt), und Kosten und Speicher; lädt er noch, die Sekunden bis dahin. Reicht der Speicher nicht, ist beides rot.
    /// Steht dort schon die Aktionszeile, bleibt nur die Klammer.
    /// </summary>
    public sealed class HackBracket
    {
        private const float BodyRisePx = 24f;
        private const float OtherRadiusPx = 24f;
        private const float LineHeight = 17f;
        private const float LabelHeight = LineHeight * 2f + 2f;

        private readonly UiTexts _texts;
        private readonly HackTexts _hacks;

        public HackBracket(UiTexts texts)
        {
            _texts = texts;
            _hacks = new HackTexts(texts);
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
                float wait = WaitOf(ability, actor);
                Rgba color = wait > 0f ? HudStyle.Dim : canPay ? new Rgba(220, 90, 255) : HudStyle.Danger;
                PaintCorners(ui, view, blockers, box, color);
                if (Preview.Interaction(input.Session, player).TargetId == 0)
                {
                    PaintLabel(ui, view, blockers, box, ability, wait);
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

        /// <summary>Sekunden, bis der Hack hier ginge: Abklingzeit, Störung oder ein Boss, der noch gegen Betäubung gefeit ist.</summary>
        private static float WaitOf(AbilityState ability, Actor target)
        {
            float wait = MathF.Max(ability.CooldownLeft, ability.JamLeft);
            bool onlyStuns = ability.HackProgram == HackProgram.Takeover || ability.HackProgram == HackProgram.Reset;
            return ability.HackKind == HackTargetKind.Boss && onlyStuns && target != null
                ? MathF.Max(wait, target.Status.StunImmunityLeft) : wait;
        }

        private void PaintLabel(List<UiItem> ui, ViewPlan view, HudBlockers blockers, RectF box, AbilityState ability, float wait)
        {
            bool canPay = ability.HackCost <= ability.Memory;
            string effect = _hacks.EffectOf(ability.HackProgram, ability.HackKind);
            string state = wait > 0f ? _texts.Fill("hud.hack_wait", (int)MathF.Ceiling(wait))
                : _texts.Fill("hud.hack_cost", (int)MathF.Ceiling(ability.HackCost), (int)MathF.Floor(ability.Memory));
            float width = MathF.Max(TextFit.Width(effect, HudStyle.SmallFont), TextFit.Width(state, HudStyle.SmallFont)) + 12f;
            float left = MathUtil.Clamp(box.Center.X - width * 0.5f, view.LogicalRect.Left + 4f,
                MathF.Max(view.LogicalRect.Left + 4f, view.LogicalRect.Right - width - 4f));
            var above = new RectF(left, box.Top - LabelHeight - 4f, width, LabelHeight);
            var below = new RectF(left, box.Bottom + 4f, width, LabelHeight);
            RectF place = above.Top < view.LogicalRect.Top + HudStyle.Margin || blockers.IsCovered(above) ? below : above;
            var first = new RectF(place.X, place.Y + 1f, place.Width, LineHeight);
            var second = new RectF(place.X, first.Bottom, place.Width, LineHeight);
            Rgba effectColor = wait > 0f ? HudStyle.Dim : ability.IsHackRisky ? HudStyle.Amber : HudStyle.Text;
            WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(place, HudStyle.Panel));
            WorldOverlay.Add(ui, blockers, view.LogicalRect,
                UiItem.Text(first, effect, HudStyle.SmallFont, effectColor, UiAlign.Center));
            WorldOverlay.Add(ui, blockers, view.LogicalRect,
                UiItem.Text(second, state, HudStyle.SmallFont, wait > 0f || canPay ? HudStyle.Dim : HudStyle.Danger, UiAlign.Center));
        }
    }
}
