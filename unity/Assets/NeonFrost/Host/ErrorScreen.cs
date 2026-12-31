using UnityEngine;
using UnityEngine.UI;

namespace NeonFrost.Host
{
    /// <summary>Zeigt statt des Spiels, was schiefging. Nichts läuft danach still weiter.</summary>
    internal sealed class ErrorScreen
    {
        private const int CanvasOrder = 100;
        private const int MaxCharacters = 2600;
        private const float Margin = 40f;
        private const float TitleHeight = 40f;
        private static readonly Color Background = new Color(0.05f, 0.05f, 0.1f, 1f);
        private static readonly Color TitleColor = new Color(1f, 0.45f, 0.4f);

        private readonly UiCanvas _canvas;

        /// <param name="title">Ein Satz: was nicht geht.</param>
        /// <param name="details">Meldungen; zu langer Text wird gekürzt, das Protokoll hat alles.</param>
        public ErrorScreen(Transform parent, string title, string details)
        {
            _canvas = new UiCanvas(parent, "Fehlerseite", CanvasOrder);
            var full = new Core.Math.RectF(0f, 0f, 1280f, 720f);
            Image back = UiCanvas.NewImage(_canvas.Area, "Grund", null);
            back.color = Background;

            // Weit über das Spielbild hinaus, damit auch die Ränder anderer Monitore bedeckt sind.
            UiCanvas.Place(back.rectTransform, full.Inflate(2000f));
            Font font = UiCanvas.LoadFont();
            AddText(font, title, 26, TitleColor, new Core.Math.RectF(Margin, Margin, 1200f, TitleHeight));
            string shown = details.Length > MaxCharacters ? details.Substring(0, MaxCharacters) + "\n..." : details;
            AddText(font, shown, 15, Color.white, new Core.Math.RectF(Margin, Margin + TitleHeight * 1.5f, 1200f, 540f));
            AddText(font, "Esc beendet das Spiel. Der ganze Text steht im Protokoll Player.log. Gib ihn deinem Agenten.", 15,
                Color.gray, new Core.Math.RectF(Margin, 660f, 1200f, TitleHeight));
        }

        public void Fit(in ScreenFrame frame) => _canvas.Fit(frame);

        private void AddText(Font font, string content, int size, Color color, Core.Math.RectF rect)
        {
            Text text = UiCanvas.NewText(_canvas.Area, "Text", font);
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiCanvas.Place(text.rectTransform, rect);
        }
    }
}
