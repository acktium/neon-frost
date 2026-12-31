using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält, wie lange Texte und Bilder in den Menüs stehen. Datei: tuning/menu.json.</summary>
    public sealed class MenuTuning
    {
        internal MenuTuning(FieldReader r)
        {
            LettersPerSecond = r.Float("lettersPerSecond", 5f, 500f, "Buchstaben je Sekunde in Gesprächen am Feuer und am Ende");
            LineHoldSeconds = r.Float("lineHoldSeconds", 0f, 30f, "so lange steht eine fertige Zeile, bis ohne Eingabe die nächste kommt");
            NoteSeconds = r.Float("noteSeconds", 1f, 60f, "so lange steht ein Hinweis unten im Titel");
            SecretSeconds = r.Float("secretSeconds", 1f, 60f, "so lange steht die Meldung über die freigeschaltete Klasse");
            StartHoldSeconds = r.Float("startHoldSeconds", 0.1f, 10f, "so lange müssen beide bereit sein, bis der Lauf beginnt");
            RestLeaveSeconds = r.Float("restLeaveSeconds", 0.1f, 10f, "so lange müssen beide bereit sein, bis es vom Feuer weitergeht");
            CaptureMaxSeconds = r.Float("captureMaxSeconds", 1f, 60f, "so lange wartet das Umbelegen auf eine Taste");
            DawnLightSeconds = r.Float("dawnLightSeconds", 1f, 120f, "nach dem Sieg: bis alle Fenster wieder leuchten");
            DawnSunSeconds = r.Float("dawnSunSeconds", 1f, 120f, "nach dem Sieg: bis es Morgen ist");
        }

        public float LettersPerSecond { get; }
        public float LineHoldSeconds { get; }
        public float NoteSeconds { get; }
        public float SecretSeconds { get; }
        public float StartHoldSeconds { get; }
        public float RestLeaveSeconds { get; }
        public float CaptureMaxSeconds { get; }
        public float DawnLightSeconds { get; }
        public float DawnSunSeconds { get; }
    }
}
