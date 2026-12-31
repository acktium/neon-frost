// Die Schwellen der Eingabe brauchen genau eine Quelle in tuning/ (input.json).
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Schwellen und Wiederholzeiten der Eingabe. Die Totzone steht in options/dead_zone. Datei: tuning/input.json.</summary>
    public sealed class InputTuning
    {
        internal InputTuning(FieldReader r)
        {
            OuterMargin = r.Float("outerMargin", 0f, 0.3f, "so weit vor dem Anschlag gilt der Stick als voll ausgeschlagen");
            AimExtra = r.Float("aimExtra", 0f, 0.5f, "der rechte Stick zielt erst ab Totzone plus diesem Wert");
            TriggerThreshold = r.Float("triggerThreshold", 0.05f, 0.95f, "ab hier gilt ein Trigger als gedrückt");
            MenuStick = r.Float("menuStick", 0.2f, 0.95f, "ab hier gilt der linke Stick im Menü als Richtung");
            SneakBelow = r.Float("sneakBelow", 0.1f, 1f, "bis zu diesem Ausschlag beginnt Schleichen am Gamepad");
            SneakUntil = r.Float("sneakUntil", 0.1f, 1f, "erst über diesem Ausschlag endet es wieder");
            RepeatDelaySeconds = r.Float("repeatDelaySeconds", 0.1f, 2f, "Zeit bis zur ersten Wiederholung im Menü");
            RepeatIntervalSeconds = r.Float("repeatIntervalSeconds", 0.03f, 1f, "Zeit zwischen weiteren Wiederholungen");
        }

        public float OuterMargin { get; }
        public float AimExtra { get; }
        public float TriggerThreshold { get; }
        public float MenuStick { get; }
        public float SneakBelow { get; }
        public float SneakUntil { get; }
        public float RepeatDelaySeconds { get; }
        public float RepeatIntervalSeconds { get; }
    }
}
