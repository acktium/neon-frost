using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Sagt, wem welche Bildhälfte gehört (W-40): immer ein dünner Streifen in Bruderfarbe, beim Teilen kurz ein
    /// Namensschild. Zeigt auch kurz den Zoom, wenn ihn jemand verstellt.
    /// </summary>
    public sealed class SplitLabels
    {
        private const float StripHeight = 4f;
        private const float FadeSeconds = 0.4f;
        private const float PercentPerOne = 100f;

        private readonly UiTexts _texts;
        private readonly HudTuning _tuning;
        private float _nameLeft;
        private float _zoomLeft;
        private bool _wasSplit;

        public SplitLabels(UiTexts texts, HudTuning tuning)
        {
            _tuning = tuning;
            _texts = texts;
        }

        public void Paint(List<UiItem> ui, in HudInput input)
        {
            FramePlan plan = input.Plan;
            bool isSplit = plan.ViewCount > 1;
            _nameLeft = isSplit && !_wasSplit ? _tuning.SplitNameSeconds : _nameLeft - input.DeltaSeconds;
            _zoomLeft = input.ZoomChanged ? _tuning.ZoomLabelSeconds : _zoomLeft - input.DeltaSeconds;
            _wasSplit = isSplit;
            if (isSplit)
            {
                for (int i = 0; i < plan.ViewCount; i++)
                {
                    PaintOwner(ui, plan.View(i), plan.SplitBlend);
                }
            }

            if (_zoomLeft > 0f)
            {
                int percent = (int)System.Math.Round(plan.View(0).Zoom * PercentPerOne);
                var area = new RectF(ViewPlan.LogicalWidth * 0.5f - 70f, ViewPlan.LogicalHeight - 60f, 140f, 28f);
                Rgba color = HudStyle.Text.Faded(MathUtil.Clamp01(_zoomLeft / FadeSeconds));
                ui.Add(UiItem.Text(area, _texts.Fill("hud.zoom", percent), HudStyle.NormalFont, color, UiAlign.Center));
            }
        }

        private void PaintOwner(List<UiItem> ui, ViewPlan view, float blend)
        {
            if (view.Brother == ViewPlan.BothBrothers)
            {
                return;
            }

            RectF area = view.LogicalRect;
            Rgba color = HudStyle.OfBrother(view.Brother).Faded(blend);
            ui.Add(UiItem.Panel(new RectF(area.X, area.Y, area.Width, StripHeight), color));
            if (_nameLeft <= 0f)
            {
                return;
            }

            float strength = MathUtil.Clamp01(_nameLeft / FadeSeconds);
            var plate = new RectF(area.Center.X - 60f, area.Y + 116f, 120f, 30f);
            ui.Add(UiItem.Panel(plate, HudStyle.Panel.Faded(strength)));
            ui.Add(UiItem.Text(plate, _texts.Get(HudStyle.NameKey(view.Brother)), HudStyle.BigFont,
                HudStyle.OfBrother(view.Brother).Faded(strength), UiAlign.Center));
        }
    }
}
