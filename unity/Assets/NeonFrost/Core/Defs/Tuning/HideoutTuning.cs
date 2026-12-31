using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Verstecke: Reichweite, Zeugen, Suche und Herausziehen. Datei: tuning/hideout.json.</summary>
    public sealed class HideoutTuning
    {
        internal HideoutTuning(FieldReader r)
        {
            RangePx = r.Float("rangePx", 10f, 200f, "Reichweite bis zur Kante des Verstecks");
            EnterNoiseRadiusPx = r.Float("enterNoiseRadiusPx", 0f, 1000f, "Hörweite beim Einsteigen");
            LeaveNoiseRadiusPx = r.Float("leaveNoiseRadiusPx", 0f, 1000f, "Hörweite beim Aussteigen");
            PulledNoiseRadiusPx = r.Float("pulledNoiseRadiusPx", 0f, 1000f, "Hörweite, wenn jemand herausgezogen wird");
            SneakNoiseFactor = r.Float("sneakNoiseFactor", 0f, 1f, "Faktor auf die Hörweite, wer dabei schleicht");
            SeenRangePx = r.Float("seenRangePx", 0f, 2000f, "so weit fällt das Einsteigen auf, mit Sichtlinie");
            KnownSeconds = r.Float("knownSeconds", 0f, 120f, "so lange bleibt ein bekanntes Versteck bekannt");
            ReportRangePx = r.Float("reportRangePx", 0f, 3000f, "so weit kommen Gegner zu einem gemeldeten Versteck");
            OpenReachPx = r.Float("openReachPx", 10f, 200f, "so nah an der Kante beginnt das Herausholen");
            OpenSeconds = r.Float("openSeconds", 0.1f, 20f, "so lange dauert es, einen Bruder herauszuholen");
            PulledStunSeconds = r.Float("pulledStunSeconds", 0f, 10f, "Betäubung des Herausgezogenen");
            SafeSeconds = r.Float("safeSeconds", 0f, 10f, "Schutzzeit nach jedem Verlassen");
            DiscoverRangePx = r.Float("discoverRangePx", 0f, 1000f, "so nah bemerkt ein Suchender das Versteck");
            DiscoverSeconds = r.Float("discoverSeconds", 0.1f, 60f, "so lange braucht er dafür");
            CalmRangePx = r.Float("calmRangePx", 0f, 1000f, "so nah bemerkt es, wer gar nicht sucht");
            CalmDiscoverFactor = r.Float("calmDiscoverFactor", 0f, 1f, "Tempofaktor dessen, der gar nicht sucht");
            DiscoverNearFactor = r.Float("discoverNearFactor", 0.1f, 5f, "Tempofaktor direkt davor");
            DiscoverFarFactor = r.Float("discoverFarFactor", 0.1f, 5f, "Tempofaktor am Rand der Reichweite");
            DiscoverDecaySeconds = r.Float("discoverDecaySeconds", 0.1f, 60f, "Zeit, bis ein voller Verdacht vergeht");
            SuspicionDecayFactor = r.Float("suspicionDecayFactor", 1f, 20f, "so viel schneller vergisst ein Gegner den Versteckten");
        }

        public float RangePx { get; }
        public float EnterNoiseRadiusPx { get; }
        public float LeaveNoiseRadiusPx { get; }
        public float PulledNoiseRadiusPx { get; }
        public float SneakNoiseFactor { get; }
        public float SeenRangePx { get; }
        public float KnownSeconds { get; }
        public float ReportRangePx { get; }
        public float OpenReachPx { get; }
        public float OpenSeconds { get; }
        public float PulledStunSeconds { get; }
        public float SafeSeconds { get; }
        public float DiscoverRangePx { get; }
        public float DiscoverSeconds { get; }
        public float CalmRangePx { get; }
        public float CalmDiscoverFactor { get; }
        public float DiscoverNearFactor { get; }
        public float DiscoverFarFactor { get; }
        public float DiscoverDecaySeconds { get; }
        public float SuspicionDecayFactor { get; }
    }
}
