using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Sicht, Gehör, Verdacht, Suche und Niederschlag. Datei: tuning/stealth.json.</summary>
    public sealed class StealthTuning
    {
        internal StealthTuning(FieldReader r)
        {
            SightHalfAngleDegrees = r.Float("sightHalfAngleDegrees", 10f, 180f, "Sichtkegel nach jeder Seite in Ruhe");
            AlertSightHalfAngleDegrees = r.Float("alertSightHalfAngleDegrees", 10f, 180f, "Sichtkegel nach jeder Seite im Alarm");
            CloseSightPx = r.Float("closeSightPx", 0f, 300f, "so nah wird man in jede Richtung bemerkt");
            CloakedSightPx = r.Float("cloakedSightPx", 0f, 300f, "so nah wird auch ein Getarnter bemerkt");
            DetectNearSeconds = r.Float("detectNearSeconds", 0.05f, 10f, "Zeit bis zur Erkennung ganz nah");
            DetectFarSeconds = r.Float("detectFarSeconds", 0.05f, 20f, "Zeit bis zur Erkennung am Ende der Sicht");
            DetectEdgeFactor = r.Float("detectEdgeFactor", 1f, 5f, "Zeitfaktor am Rand des Sichtkegels");
            DetectAlertFactor = r.Float("detectAlertFactor", 0.1f, 1f, "Zeitfaktor bei alarmierten Gegnern");
            SuspicionDecaySeconds = r.Float("suspicionDecaySeconds", 0.1f, 20f, "Zeit, bis voller Verdacht vergessen ist");
            StareAtSuspicion = r.Float("stareAtSuspicion", 0f, 1f, "ab diesem Verdacht bleibt ein Gegner stehen und schaut her");
            SneakSightFactor = r.Float("sneakSightFactor", 0.1f, 1f, "Sichtweitenfaktor gegen Schleichende");
            SneakDetectFactor = r.Float("sneakDetectFactor", 1f, 5f, "Zeitfaktor bis zur Erkennung gegen Schleichende");
            SneakStepNoiseFactor = r.Float("sneakStepNoiseFactor", 0f, 1f, "Faktor auf die Hörweite der Schritte beim Schleichen");
            WallNoiseFactor = r.Float("wallNoiseFactor", 0f, 1f, "Faktor auf die Hörweite je Wand");
            NoiseSearchSeconds = r.Float("noiseSearchSeconds", 0f, 60f, "so lange sucht, wer etwas gehört hat");
            SearchPoints = r.Int("searchPoints", 1, 20, "Stellen, die bei einer Suche geprüft werden");
            SearchRadiusNearPx = r.Float("searchRadiusNearPx", 0f, 1000f, "Radius der ersten Suchrunde");
            SearchRadiusFarPx = r.Float("searchRadiusFarPx", 0f, 1000f, "Radius der zweiten Suchrunde");
            SearchLookSeconds = r.Float("searchLookSeconds", 0f, 20f, "Umschauen je Suchpunkt");
            PatrolSpeedFactor = r.Float("patrolSpeedFactor", 0.1f, 1f, "Tempofaktor auf Wache");
            PatrolPauseSeconds = r.Float("patrolPauseSeconds", 0f, 20f, "Halt am Wegpunkt");
            GuardLookPeriodSeconds = r.Float("guardLookPeriodSeconds", 0.5f, 60f, "Dauer eines Blickschwenks auf Posten");
            TakedownSeconds = r.Float("takedownSeconds", 0.1f, 10f, "Haltezeit für einen Niederschlag von hinten");
            TakedownRangePx = r.Float("takedownRangePx", 10f, 200f, "größter Abstand beim Niederschlag");
            TakedownSleepSeconds = r.Float("takedownSleepSeconds", 1f, 300f, "Schlaf nach einem Niederschlag");
            TakedownRobotStunSeconds = r.Float("takedownRobotStunSeconds", 1f, 300f, "Ausfall eines Roboters nach einem Niederschlag");
            TakedownNoiseRadiusPx = r.Float("takedownNoiseRadiusPx", 0f, 1000f, "Hörweite eines Niederschlags");
            TakedownMaxSuspicion = r.Float("takedownMaxSuspicion", 0f, 1f, "geht nur, solange der Verdacht darunter liegt");
            TakedownMeleePauseSeconds = r.Float("takedownMeleePauseSeconds", 0f, 5f,
                "Pause bis zum nächsten Schlag nach einem Niederschlag");
            SneakCloseSightFactor = r.Float("sneakCloseSightFactor", 0.1f, 1f, "Faktor auf closeSightPx gegen Schleichende");
            CoverNearPx = r.Float("coverNearPx", 0f, 300f, "höchstens so weit hinter einem Ding gilt es als Deckung");
            CoverClosePx = r.Float("coverClosePx", 0f, 500f, "näher als das schützt Deckung nicht vor Blicken");
            CoverStandDetectFactor = r.Float("coverStandDetectFactor", 1f, 10f,
                "Zeitfaktor bis zur Erkennung, wer hinter niedriger Deckung steht");
            CoverRevealSeconds = r.Float("coverRevealSeconds", 0f, 10f, "so lange verrät ein Schuss oder Schlag trotz Deckung");
            PatrolLookDegrees = r.Float("patrolLookDegrees", 0f, 180f, "Blickschwenk nach jeder Seite am Wegpunkt");
            ReturnSpeedFactor = r.Float("returnSpeedFactor", 0.1f, 1f, "Tempofaktor auf dem Rückweg zum Posten");
            TakedownBehindCosine = r.Float("takedownBehindCosine", -1f, 1f,
                "das Opfer schaut weg, wenn der Kosinus zwischen Blick und Bruder darunter liegt");
            TakedownFacingCosine = r.Float("takedownFacingCosine", -1f, 1f, "der Bruder schaut hin, wenn der Kosinus darüber liegt");
            TakedownGripRangeFactor = r.Float("takedownGripRangeFactor", 1f, 5f,
                "Vielfaches von takedownRangePx, um das sich das Opfer im Griff entfernen darf");
            SuspicionInGrip = r.Float("suspicionInGrip", 0f, 0.99f,
                "höchster Verdacht im Griff; unter 1 entdeckt das Opfer niemanden mehr");
            RestrictedWarnAtSuspicion = r.Float("restrictedWarnAtSuspicion", 0f, 1f,
                "ab diesem Verdacht ruft eine Wache im Sperrbereich erst eine Warnung");
            RestrictedWarnPauseSeconds = r.Float("restrictedWarnPauseSeconds", 0f, 60f, "Mindestabstand zweier solcher Warnungen");
            SuspicionAfterGrip = r.Float("suspicionAfterGrip", 0f, 1f, "Verdacht nach einem abgebrochenen Griff");
        }

        public float RestrictedWarnAtSuspicion { get; }
        public float RestrictedWarnPauseSeconds { get; }
        public float TakedownBehindCosine { get; }
        public float TakedownFacingCosine { get; }
        public float TakedownGripRangeFactor { get; }
        public float SuspicionInGrip { get; }
        public float SuspicionAfterGrip { get; }
        public float SightHalfAngleDegrees { get; }
        public float AlertSightHalfAngleDegrees { get; }
        public float CloseSightPx { get; }
        public float CloakedSightPx { get; }
        public float DetectNearSeconds { get; }
        public float DetectFarSeconds { get; }
        public float DetectEdgeFactor { get; }
        public float DetectAlertFactor { get; }
        public float SuspicionDecaySeconds { get; }
        public float StareAtSuspicion { get; }
        public float SneakSightFactor { get; }
        public float SneakDetectFactor { get; }
        public float SneakStepNoiseFactor { get; }
        public float WallNoiseFactor { get; }
        public float NoiseSearchSeconds { get; }
        public int SearchPoints { get; }
        public float SearchRadiusNearPx { get; }
        public float SearchRadiusFarPx { get; }
        public float SearchLookSeconds { get; }
        public float PatrolSpeedFactor { get; }
        public float PatrolPauseSeconds { get; }
        public float GuardLookPeriodSeconds { get; }
        public float TakedownSeconds { get; }
        public float TakedownRangePx { get; }
        public float TakedownSleepSeconds { get; }
        public float TakedownRobotStunSeconds { get; }
        public float TakedownNoiseRadiusPx { get; }
        public float TakedownMaxSuspicion { get; }
        public float TakedownMeleePauseSeconds { get; }
        public float SneakCloseSightFactor { get; }
        public float CoverNearPx { get; }
        public float CoverClosePx { get; }
        public float CoverStandDetectFactor { get; }
        public float CoverRevealSeconds { get; }
        public float PatrolLookDegrees { get; }
        public float ReturnSpeedFactor { get; }
    }
}
