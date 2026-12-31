using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using UnityEngine;
using UnityEngine.UI;

namespace NeonFrost.Host
{
    /// <summary>Legt über die Welt und unter das HUD: roten Trefferrand je Ansicht, Trennlinie und Vollbildblitz.</summary>
    internal sealed class ScreenOverlays
    {
        private const int CanvasOrder = 5;
        private const float LineWidth = 3f;
        private static readonly Color HurtColor = new Color(0.75f, 0.02f, 0.06f, 0.6f);

        private readonly Image[] _hurt = new Image[FramePlan.MaxViews];
        private readonly Image _divider;
        private readonly Image _flash;

        public ScreenOverlays(Transform parent)
        {
            Canvas = new UiCanvas(parent, "Bildeffekte", CanvasOrder);
            Sprite vignette = HostTextures.Vignette();
            for (int i = 0; i < _hurt.Length; i++)
            {
                _hurt[i] = UiCanvas.NewImage(Canvas.Area, "Trefferrand", vignette);
            }

            _divider = UiCanvas.NewImage(Canvas.Area, "Trennlinie", HostTextures.Divider());
            _flash = UiCanvas.NewImage(Canvas.Area, "Blitz", null);
        }

        public UiCanvas Canvas { get; }

        public void Show(FramePlan plan, in ScreenFrame frame)
        {
            Canvas.Fit(frame);
            for (int i = 0; i < _hurt.Length; i++)
            {
                float strength = i < plan.ViewCount ? Mathf.Clamp01(plan.View(i).HurtVignette) : 0f;
                _hurt[i].enabled = strength > 0f;
                if (strength > 0f)
                {
                    _hurt[i].color = new Color(HurtColor.r, HurtColor.g, HurtColor.b, HurtColor.a * strength);
                    UiCanvas.Place(_hurt[i].rectTransform, plan.View(i).LogicalRect);
                }
            }

            ShowDivider(plan);
            float flash = Mathf.Clamp01(plan.Post.Flash);
            _flash.enabled = flash > 0f;
            Color color = WorldUnits.Tint(plan.Post.FlashColor);
            color.a = flash;
            _flash.color = color;
            UiCanvas.Place(_flash.rectTransform, new RectF(0f, 0f, ViewPlan.LogicalWidth, ViewPlan.LogicalHeight));
        }

        private void ShowDivider(FramePlan plan)
        {
            DividerLine line = plan.Divider;
            _divider.enabled = line.Growth > 0f && plan.ViewCount == FramePlan.MaxViews;
            if (!_divider.enabled)
            {
                return;
            }

            // Die Linie wächst vom Ursprung aus nach beiden Seiten.
            float start = line.Origin * (1f - line.Growth);
            RectF first = plan.View(0).LogicalRect;
            UiCanvas.Place(_divider.rectTransform, line.Vertical
                ? new RectF(first.Right - LineWidth * 0.5f, start * ViewPlan.LogicalHeight, LineWidth,
                    line.Growth * ViewPlan.LogicalHeight)
                : new RectF(start * ViewPlan.LogicalWidth, first.Bottom - LineWidth * 0.5f, line.Growth * ViewPlan.LogicalWidth,
                    LineWidth));
        }
    }
}
