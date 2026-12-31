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
    /// und Fortschritt beim Halten. Darunter steht klein, was es bringt (PromptDetails). Sucht einen Platz, der keinen
    /// Bruder, kein Ziel und nicht den Hinweis des anderen verdeckt; passt die Erklärung nirgends hin, entfällt sie.
    /// </summary>
    public sealed class PromptPainter
    {
        private const float Height = 26f;
        private const float Gap = 8f;
        private const string MissingCredits = "stations.no_credits";
        private const float MaxWidth = 600f;
        private const float DetailWidth = 460f;
        private const float DetailBottom = 6f;

        private readonly UiTexts _texts;
        private readonly KeyNames _keys;
        private readonly PickupNames _pickups;
        private readonly PromptDetails _details;
        private readonly RectF[] _candidates = new RectF[6];
        private readonly TextBlock[] _blocks = { new TextBlock(), new TextBlock() };

        // Hinweis des Bruders, der in diesem Bild schon dran war; ohne Breite gibt es keinen.
        private RectF _taken;
        private string _takenDetail;

        public PromptPainter(UiTexts texts, KeyNames keys, PickupNames pickups)
        {
            _texts = texts;
            _keys = keys;
            _pickups = pickups;
            _details = new PromptDetails(texts, pickups);
        }

        /// <summary>Vor dem ersten Bruder jedes Bildes.</summary>
        public void Begin()
        {
            _taken = default;
            _takenDetail = null;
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
            int brother = (int)player.Brother;
            if (!isBlocked && TerminalPreview.HasChoice(input.Session, player))
            {
                text = _texts.Fill("hud.prompt_switch", "text", text, "key", _keys.Of(input.KindOf(brother), GameAction.NextHack));
            }

            ViewPlan view = input.Plan.ViewOf(brother);
            float width = System.Math.Min(MaxWidth, TextFit.Width(text, HudStyle.NormalFont) + Gap * 2f);

            // Stehen beide im selben Bild vor demselben Ding, genügt dieselbe Erklärung einmal.
            string detail = _details.Of(input.Session, player, preview);
            detail = input.Plan.ViewCount == 1 && detail == _takenDetail ? null : detail;
            float detailHeight = detail == null ? 0f : _blocks[brother].Fit(detail, DetailWidth, HudStyle.SmallFont) + DetailBottom;
            float fullWidth = detail == null ? width : System.Math.Max(width, _blocks[brother].Width + Gap * 2f);
            if (!TryPlace(view, preview.Pos, fullWidth, Height + detailHeight, blockers, out RectF place) && detail != null)
            {
                detail = null;
                TryPlace(view, preview.Pos, width, Height, blockers, out place);
            }

            _taken = place;
            _takenDetail = detail;
            NeonFrame.Plate(ui, place, isBlocked ? HudStyle.Dim : HudStyle.OfBrother(brother));
            ui.Add(TextFit.Line(new RectF(place.X + Gap, place.Y, place.Width - Gap * 2f, Height), text, HudStyle.NormalFont,
                isBlocked ? HudStyle.Dim : HudStyle.Text, UiAlign.Center));
            if (detail != null)
            {
                _blocks[brother].PaintFitted(ui, new RectF(place.X + Gap, place.Y + Height, place.Width - Gap * 2f, detailHeight),
                    HudStyle.Dim, UiAlign.Center);
            }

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
            Pickup pickup = floor.FindPickup(id);
            return pickup == null ? "" : _pickups.Of(pickup) ?? "";
        }

        // Über dem Ziel, darunter, daneben, zuletzt weiter weg: der erste freie Platz gilt. Falsch, wenn keiner frei ist; dann
        // nennt place den, der wenigstens den anderen Hinweis nicht verdeckt.
        private bool TryPlace(ViewPlan view, Vec2 target, float width, float height, HudBlockers blockers, out RectF place)
        {
            RectF figure = HudLayout.FigureOf(view, target);
            float centered = figure.Center.X - width * 0.5f;
            _candidates[0] = new RectF(centered, figure.Top - height - Gap, width, height);
            _candidates[1] = new RectF(centered, figure.Bottom + Gap, width, height);
            _candidates[2] = new RectF(figure.Right + Gap, figure.Center.Y - height * 0.5f, width, height);
            _candidates[3] = new RectF(figure.Left - Gap - width, figure.Center.Y - height * 0.5f, width, height);
            _candidates[4] = new RectF(centered, figure.Top - height - Height * 2f - Gap, width, height);
            _candidates[5] = new RectF(centered, figure.Bottom + Height * 2f + Gap, width, height);
            place = KeepInside(view.LogicalRect, _candidates[4]);
            bool isFallbackFree = !place.Overlaps(_taken);
            for (int i = 0; i < _candidates.Length; i++)
            {
                RectF candidate = KeepInside(view.LogicalRect, _candidates[i]);
                if (candidate.Overlaps(_taken))
                {
                    continue;
                }

                if (!blockers.IsCovered(candidate))
                {
                    place = candidate;
                    return true;
                }

                place = isFallbackFree ? place : candidate;
                isFallbackFree = true;
            }

            return false;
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
