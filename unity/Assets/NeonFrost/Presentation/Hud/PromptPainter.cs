using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Schreibt neben das Ziel der Aktionstaste, was sie jetzt täte: Taste des Bruders, Handlung, Preis, Hinderungsgrund
    /// und Fortschritt beim Halten. Sucht einen Platz, der keinen Bruder und kein Ziel verdeckt.
    /// </summary>
    public sealed class PromptPainter
    {
        private const float Height = 26f;
        private const float Gap = 8f;
        private const string MissingCredits = "stations.no_credits";
        private const float MaxWidth = 600f;

        private readonly UiTexts _texts;
        private readonly KeyNames _keys;
        private readonly PickupNames _pickups;
        private readonly RectF[] _candidates = new RectF[6];

        public PromptPainter(UiTexts texts, KeyNames keys, PickupNames pickups)
        {
            _texts = texts;
            _keys = keys;
            _pickups = pickups;
        }

        public void Paint(List<UiItem> ui, Player player, in HudInput input, HudBlockers blockers)
        {
            InteractionPreview preview = Preview.Interaction(input.Session, player);
            if (preview.TargetId == 0)
            {
                return;
            }

            bool isBlocked = preview.Refusal.Length > 0;
            string holdKey = !input.Session.Run.Options.TapsToInteract ? "hud.prompt_hold"
                : player.Interaction.IsTapped ? "hud.prompt_tapped" : "hud.prompt_tap";
            string text = TextOf(preview, input.Floor, input.Session.Run.Credits, input.KindOf((int)player.Brother), holdKey);
            float width = System.Math.Min(MaxWidth, TextFit.Width(text, HudStyle.NormalFont) + Gap * 2f);
            ViewPlan view = input.Plan.ViewOf((int)player.Brother);
            RectF place = PlaceFor(view, preview.Pos, width, blockers);
            ui.Add(UiItem.Panel(place, HudStyle.Panel));
            ui.Add(TextFit.Line(new RectF(place.X + Gap, place.Y, place.Width - Gap * 2f, place.Height), text, HudStyle.NormalFont,
                isBlocked ? HudStyle.Dim : HudStyle.Text, UiAlign.Center));
            float progress = player.Interaction.TargetId == preview.TargetId ? player.Interaction.Progress : 0f;
            if (progress > 0f)
            {
                ui.Add(UiItem.Bar(new RectF(place.X, place.Bottom - 4f, place.Width, 4f), progress,
                    HudStyle.OfBrother((int)player.Brother), HudStyle.BarBack));
            }
        }

        private string TextOf(in InteractionPreview preview, FloorState floor, int credits, DeviceKind device, string holdKey)
        {
            // Ein Fund hat keinen Textschlüssel: Er heißt wie sein Inhalt, und den will man auch wissen, wenn er zu teuer ist.
            // Dasselbe gilt für Dienste mit Preis.
            bool isPickup = preview.TextKey.Length == 0;
            string refusal = preview.Refusal.Length > 0 ? _keys.Fill(_texts.Get(preview.Refusal), device) : "";
            if (preview.Refusal == MissingCredits)
            {
                refusal = _texts.Fill("hud.prompt_missing", preview.PriceCredits - credits);
            }

            if (refusal.Length > 0 && !isPickup && preview.PriceCredits <= 0)
            {
                return refusal;
            }

            string action = isPickup ? NameOf(floor, preview.TargetId) : _keys.Fill(_texts.Get(preview.TextKey), device);
            if (preview.PriceCredits > 0)
            {
                action = _texts.Fill("hud.prompt_price", "text", action, "n", _texts.Number(preview.PriceCredits));
            }
            else if (preview.PriceCredits < 0)
            {
                action = _texts.Fill("hud.prompt_gain", "text", action, "n", _texts.Number(-preview.PriceCredits));
            }

            if (refusal.Length > 0)
            {
                return _texts.Fill("hud.prompt_blocked", "name", action, "text", refusal);
            }

            return _texts.Fill(preview.Seconds > 0f ? holdKey : "hud.prompt", "key", _keys.Of(device, GameAction.Interact),
                "text", action);
        }

        private string NameOf(FloorState floor, int id)
        {
            for (int i = 0; i < floor.Pickups.Count; i++)
            {
                if (floor.Pickups[i].Id == id)
                {
                    return _pickups.Of(floor.Pickups[i]) ?? "";
                }
            }

            return "";
        }

        // Über dem Ziel, darunter, daneben, und zuletzt am unteren Rand der Ansicht: der erste freie Platz gilt.
        private RectF PlaceFor(ViewPlan view, Vec2 target, float width, HudBlockers blockers)
        {
            RectF figure = HudLayout.FigureOf(view, target);
            float centered = figure.Center.X - width * 0.5f;
            _candidates[0] = new RectF(centered, figure.Top - Height - Gap, width, Height);
            _candidates[1] = new RectF(centered, figure.Bottom + Gap, width, Height);
            _candidates[2] = new RectF(figure.Right + Gap, figure.Center.Y - Height * 0.5f, width, Height);
            _candidates[3] = new RectF(figure.Left - Gap - width, figure.Center.Y - Height * 0.5f, width, Height);
            _candidates[4] = new RectF(centered, figure.Top - Height * 3f - Gap, width, Height);
            _candidates[5] = new RectF(centered, figure.Bottom + Height * 2f + Gap, width, Height);
            for (int i = 0; i < _candidates.Length; i++)
            {
                RectF place = KeepInside(view.LogicalRect, _candidates[i]);
                if (!blockers.IsCovered(place))
                {
                    return place;
                }
            }

            return KeepInside(view.LogicalRect, _candidates[4]);
        }

        private static RectF KeepInside(RectF view, RectF rect)
        {
            float x = MathUtil.Clamp(rect.X, view.Left + HudStyle.Margin, view.Right - HudStyle.Margin - rect.Width);
            float y = MathUtil.Clamp(rect.Y, view.Top + HudStyle.Margin,
                view.Bottom - HudStyle.Margin * 2f - HudLayout.PanelHeight - rect.Height);
            return new RectF(x, y, rect.Width, rect.Height);
        }
    }
}
