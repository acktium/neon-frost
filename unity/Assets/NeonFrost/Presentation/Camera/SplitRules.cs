namespace NeonFrost.Presentation.Camera
{
    /// <summary>Nennt die drei Einstellungen für das geteilte Bild.</summary>
    public enum SplitMode
    {
        Auto,
        Always,
        Never
    }

    /// <summary>Nennt, wie die Hälften liegen.</summary>
    public enum SplitAxis
    {
        /// <summary>Links und rechts, Trennlinie senkrecht (Vorgabe, einzige Form der Vorlage).</summary>
        SideBySide,

        /// <summary>Oben und unten, Trennlinie waagrecht.</summary>
        Stacked
    }

    /// <summary>Nennt die drei Geschwindigkeiten des Übergangs.</summary>
    public enum BlendSpeed
    {
        Fast,
        Normal,
        Slow
    }

    /// <summary>Hält, was die Brüder am geteilten Bild einstellen können.</summary>
    public sealed class SplitOptions
    {
        public SplitMode Mode { get; set; } = SplitMode.Auto;
        public SplitAxis Axis { get; set; } = SplitAxis.SideBySide;

        /// <summary>Sitzplatz: 0 oder 1, der Bruder, der links sitzt (bei Oben/Unten: der die obere Hälfte bekommt).</summary>
        public int LeftBrother { get; set; }

        public BlendSpeed Blend { get; set; } = BlendSpeed.Normal;

        /// <summary>So viele Zoomstufen weiter weg zeigt das geteilte Bild (0 bis 2).</summary>
        public int ZoomStepsOut { get; set; } = 1;
    }

    /// <summary>
    /// Hält alle Schwellen und Zeiten der Teilung. Breite und Höhe sind Anteile der sichtbaren Welt im gemeinsamen Bild.
    /// </summary>
    public sealed class SplitRules
    {
        public float SplitWidth { get; set; } = 0.80f;
        public float SplitHeight { get; set; } = 0.62f;

        /// <summary>Ab hier wird sofort geteilt, auch kurz nach dem letzten Wechsel: Sonst liefe ein Bruder aus dem Bild.</summary>
        public float InstantWidth { get; set; } = 0.90f;

        public float InstantHeight { get; set; } = 0.78f;
        public float MergeWidth { get; set; } = 0.50f;
        public float MergeHeight { get; set; } = 0.34f;

        /// <summary>Mindestzeit seit dem letzten Wechsel.</summary>
        public float MinSeconds { get; set; } = 2.5f;

        /// <summary>Mindestzeit vor dem Vereinen im Bosskampf.</summary>
        public float BossMergeSeconds { get; set; } = 6f;

        /// <summary>Kleinster Abstand längs der Teilung (Anteil der Sicht), ab dem die Trennrichtung die Seite bestimmt.</summary>
        public float SideMinShare { get; set; } = 0.10f;

        /// <summary>So groß muss der Abstand längs der Teilung im Verhältnis zum Abstand quer dazu mindestens sein.</summary>
        public float SideMinRatio { get; set; } = 0.6f;

        public float FastBlendSeconds { get; set; } = 0.30f;
        public float NormalBlendSeconds { get; set; } = 0.55f;
        public float SlowBlendSeconds { get; set; } = 0.90f;

        public float BlendSeconds(BlendSpeed speed)
        {
            return speed == BlendSpeed.Fast ? FastBlendSeconds : speed == BlendSpeed.Slow ? SlowBlendSeconds : NormalBlendSeconds;
        }
    }
}
