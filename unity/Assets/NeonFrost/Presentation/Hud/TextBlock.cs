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

        /// <summary>Breite der längsten Zeile nach Fit.</summary>
        public float Width { get; private set; }

        /// <summary>Zeichnet den Absatz ab der Oberkante von area und gibt seine Unterkante zurück.</summary>
        public float Paint(List<UiItem> target, string text, RectF area, float fontSize, Rgba color, UiAlign align = UiAlign.Left)
        {
            Fit(text, area.Width, fontSize);
            return TextFit.PaintLines(target, _lines, area, fontSize, color, align);
        }

        /// <summary>Bricht den Absatz auf diese Breite um und gibt seine Höhe zurück; danach passt ihn PaintFitted ein.</summary>
        public float Fit(string text, float width, float fontSize)
        {
            if (!ReferenceEquals(text, _text) || _width != width || _fontSize != fontSize)
            {
                _text = text;
                _width = width;
                _fontSize = fontSize;
                _lines = TextFit.Wrap(text, width, fontSize);
                Width = 0f;
                for (int i = 0; i < _lines.Count; i++)
                {
                    Width = System.Math.Max(Width, TextFit.Width(_lines[i], fontSize));
                }
            }

            return _lines.Count * TextFit.LineHeight(fontSize);
        }

        /// <summary>Zeichnet die Zeilen von Fit; area muss mindestens Width breit sein.</summary>
        public void PaintFitted(List<UiItem> target, RectF area, Rgba color, UiAlign align)
        {
            TextFit.PaintLines(target, _lines, area, _fontSize, color, align);
        }
    }
}
