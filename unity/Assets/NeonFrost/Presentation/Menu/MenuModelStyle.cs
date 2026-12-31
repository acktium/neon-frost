using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu
{
    /// <summary>Hält Farben und Maße einer Menüliste in logischen Pixeln; Vorgaben sind die Farben der Vorlage.</summary>
    public sealed class MenuModelStyle
    {
        public float RowHeight { get; set; } = 40f;
        public float RowGap { get; set; } = 4f;
        public float FontSize { get; set; } = 21f;
        public float Padding { get; set; } = 16f;

        /// <summary>Breite des Bereichs rechts, in dem der Wert steht.</summary>
        public float ValueWidth { get; set; } = 260f;

        /// <summary>Breite der Zahl rechts neben einem Schieber.</summary>
        public float SliderTextWidth { get; set; } = 80f;

        public float SliderHeight { get; set; } = 8f;

        /// <summary>Zeilen ohne Wert stehen mittig wie im Hauptmenü der Vorlage.</summary>
        public bool IsCentered { get; set; } = true;

        /// <summary>Bilder für Auswahlband und Pfeile; ohne sie gibt es nur Flächen.</summary>
        public HudIcons Icons { get; set; }

        public Rgba Row { get; set; } = new Rgba(6, 9, 20, 120);
        public Rgba SelectedRow { get; set; } = new Rgba(22, 46, 74, 225);
        public Rgba Marker { get; set; } = new Rgba(80, 220, 255);
        public Rgba Label { get; set; } = new Rgba(202, 212, 236);

        /// <summary>Schrift der gewählten Zeile; sie ist außerdem fett.</summary>
        public Rgba SelectedLabel { get; set; } = new Rgba(255, 255, 255);
        public Rgba DisabledLabel { get; set; } = new Rgba(172, 182, 208, 110);
        public Rgba Value { get; set; } = new Rgba(255, 190, 90);
        public Rgba SliderBack { get; set; } = new Rgba(60, 70, 100);
    }
}
