using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>Nennt die vier Bausteine, aus denen HUD und Menüs bestehen.</summary>
    public enum UiKind
    {
        Panel,
        Bar,
        Sprite,
        Text
    }

    /// <summary>Richtet Text in seinem Rechteck aus; senkrecht steht er immer mittig.</summary>
    public enum UiAlign
    {
        Left,
        Center,
        Right
    }

    /// <summary>Beschreibt ein Oberflächen-Element in logischen 1280 x 720; Reihenfolge der Liste ist Zeichenreihenfolge.</summary>
    public struct UiItem
    {
        // Unity erzeugt Fett künstlich; darunter verschmelzen Buchstaben und Umlautpunkte.
        private const float SmallestBold = 21f;

        public UiKind Kind;
        public RectF Rect;
        public Rgba Color;

        /// <summary>Nur Balken: Farbe des leeren Teils.</summary>
        public Rgba BackColor;

        /// <summary>Nur Balken: gefüllter Anteil 0..1, von links.</summary>
        public float Fill;

        /// <summary>Nur Text: der Inhalt.</summary>
        public string Content;

        /// <summary>Nur Text: Schriftgröße in logischen Pixeln.</summary>
        public float FontSize;

        public UiAlign Align;

        /// <summary>Nur Text: fett, für Titel und Auswahl.</summary>
        public bool IsBold;

        /// <summary>Nur Bild: die Bildkennung.</summary>
        public SpriteRef Image;

        public static UiItem Panel(RectF rect, Rgba color)
        {
            return new UiItem { Kind = UiKind.Panel, Rect = rect, Color = color };
        }

        public static UiItem Bar(RectF rect, float fill, Rgba color, Rgba backColor)
        {
            return new UiItem
            {
                Kind = UiKind.Bar, Rect = rect, Fill = MathUtil.Clamp01(fill), Color = color, BackColor = backColor
            };
        }

        public static UiItem Sprite(RectF rect, SpriteRef image, Rgba tint)
        {
            return new UiItem { Kind = UiKind.Sprite, Rect = rect, Image = image, Color = tint };
        }

        public static UiItem Text(RectF rect, string content, float fontSize, Rgba color, UiAlign align = UiAlign.Left,
            bool isBold = false)
        {
            return new UiItem
            {
                Kind = UiKind.Text, Rect = rect, Content = content, FontSize = fontSize, Color = color, Align = align,
                IsBold = isBold && fontSize >= SmallestBold
            };
        }
    }
}
