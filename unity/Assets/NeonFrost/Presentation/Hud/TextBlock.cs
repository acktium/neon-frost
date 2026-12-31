using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Merkt sich einen umgebrochenen Absatz und bricht ihn nur neu um, wenn sich Text oder Breite ändern.</summary>
    public sealed class TextBlock
    {
        private string _text;
        private float _width;
        private float _fontSize;
        private List<string> _lines = new List<string>();

        /// <summary>Zeichnet den Absatz ab der Oberkante von area und gibt seine Unterkante zurück.</summary>
        public float Paint(List<UiItem> target, string text, RectF area, float fontSize, Rgba color, UiAlign align = UiAlign.Left)
        {
            if (!ReferenceEquals(text, _text) || _width != area.Width || _fontSize != fontSize)
            {
                _text = text;
                _width = area.Width;
                _fontSize = fontSize;
                _lines = TextFit.Wrap(text, area.Width, fontSize);
            }

            return TextFit.PaintLines(target, _lines, area, fontSize, color, align);
        }
    }
}
