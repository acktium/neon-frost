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
            CityDriftSeconds = r.Float("cityDriftSeconds", 5f, 600f,
                "die Stadt hinter den Menüs wandert in dieser Zeit einmal hin und her");
            TowerBlinkSeconds = r.Float("towerBlinkSeconds", 0.5f, 30f,
                "so lange dauert ein Blinken des roten Lichts auf dem Polaris-Turm");
            SearchLightSeconds = r.Float("searchLightSeconds", 5f, 300f,
                "so lange schwenkt ein Suchscheinwerfer im Titel einmal hin und her");
            SnowFlakes = r.Int("snowFlakes", 0, 300,
                "Schneeflocken in Titel, Heldenwahl, Statistik und Siegbild");
            CampSnowFlakes = r.Int("campSnowFlakes", 0, 300,
                "Schneeflocken am Lagerfeuer");
            SnowMinPxPerSecond = r.Float("snowMinPxPerSecond", 1f, 300f,
                "Tempo der langsamsten Flocke in den Menüs");
            SnowMaxPxPerSecond = r.Float("snowMaxPxPerSecond", 1f, 300f,
                "Tempo der schnellsten Flocke in den Menüs");
            SnowWindFactor = r.Float("snowWindFactor", -2f, 2f,
                "Wind in den Menüs: seitliches Tempo als Anteil des Falltempos, negativ weht nach links");
            CampLitStart = r.Float("campLitStart", 0f, 1f,
                "Lagerfeuer: Anteil heller Fenster in der Stadt, bevor eine Ebene geschafft ist");
            CampLitPerFloor = r.Float("campLitPerFloor", 0f, 1f,
                "Lagerfeuer: so viel heller wird die Stadt mit jeder geschafften Ebene");
            TreeBlinkSeconds = r.Float("treeBlinkSeconds", 0.5f, 30f,
                "so lange dauert ein Blinken des langsamsten Lichts am Weihnachtsbaum");
            SparkRiseSeconds = r.Float("sparkRiseSeconds", 0.2f, 30f,
                "so lange steigt ein Funke aus der Feuertonne");
            EndingLights = r.Int("endingLights", 0, 100, "Lichtpunkte im Bild eines Endes");
            EndingLightPxPerSecond = r.Float("endingLightPxPerSecond", 0f, 200f, "mittleres Tempo der Lichtpunkte im Bild eines Endes");
            RideSeconds = r.Float("rideSeconds", 1f, 60f, "so lange fährt der Aufzug im End Tower von einer Etage zur nächsten");
            RideLockSeconds = r.Float("rideLockSeconds", 0f, 10f, "Aufzug: so lange nach der Abfahrt gilt noch kein Überspringen");
            RideLiftStart = r.Float("rideLiftStart", 0f, 260f,
                "Aufzug: so viele Pixel liegt die Stadt in der untersten Etage höher als im Titel");
            RideLiftEnd = r.Float("rideLiftEnd", 0f, 260f, "Aufzug: dasselbe in der obersten Etage; weniger heißt, die Stadt sinkt");
            RideFireStart = r.Float("rideFireStart", 0f, 1f, "Aufzug: wie stark die Stadt unten brennt, 0 bis 1");
            RideFireEnd = r.Float("rideFireEnd", 0f, 1f, "Aufzug: wie stark die Stadt oben brennt, 0 bis 1");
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
        public float CityDriftSeconds { get; }
        public float TowerBlinkSeconds { get; }
        public float SearchLightSeconds { get; }
        public int SnowFlakes { get; }
        public int CampSnowFlakes { get; }
        public float SnowMinPxPerSecond { get; }
        public float SnowMaxPxPerSecond { get; }
        public float SnowWindFactor { get; }
        public float CampLitStart { get; }
        public float CampLitPerFloor { get; }
        public float TreeBlinkSeconds { get; }
        public float SparkRiseSeconds { get; }
        public int EndingLights { get; }
        public float EndingLightPxPerSecond { get; }
        public float RideSeconds { get; }
        public float RideLockSeconds { get; }
        public float RideLiftStart { get; }
        public float RideLiftEnd { get; }
        public float RideFireStart { get; }
        public float RideFireEnd { get; }
    }
}
