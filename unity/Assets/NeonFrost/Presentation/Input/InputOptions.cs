namespace NeonFrost.Presentation.Input
{
    /// <summary>Hält Schwellen und Zeiten der Eingabe; Vorgaben sind die Werte der Vorlage.</summary>
    public sealed class InputOptions
    {
        /// <summary>Totzone der Sticks; Stufen der Vorlage: 0,12 / 0,22 / 0,32. Der InputMapper begrenzt auf 0,05 bis 0,6.</summary>
        public float DeadZone { get; set; } = 0.22f;

        /// <summary>So weit vor dem Anschlag gilt der Stick schon als voll ausgeschlagen.</summary>
        public float OuterMargin { get; set; } = 0.05f;

        /// <summary>Der rechte Stick zielt erst ab Totzone plus diesem Wert.</summary>
        public float AimExtra { get; set; } = 0.13f;

        public float TriggerThreshold { get; set; } = 0.35f;

        /// <summary>Ab diesem Ausschlag gilt der linke Stick im Menü als Richtung.</summary>
        public float MenuStick { get; set; } = 0.6f;

        /// <summary>Bis zu diesem Ausschlag beginnt Schleichen am Gamepad.</summary>
        public float SneakBelow { get; set; } = 0.62f;

        /// <summary>Erst über diesem Ausschlag endet Schleichen wieder.</summary>
        public float SneakUntil { get; set; } = 0.72f;

        /// <summary>Sekunden bis zur ersten Wiederholung einer gehaltenen Menürichtung.</summary>
        public float RepeatDelay { get; set; } = 0.35f;

        /// <summary>Sekunden zwischen den weiteren Wiederholungen.</summary>
        public float RepeatInterval { get; set; } = 0.13f;
    }
}
