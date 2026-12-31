using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält Zeiten, Grenzen und Maße der Anzeigen im Spiel: Balken über den Brüdern, Hinweise, Leine.
    /// Datei: tuning/hud.json.
    /// </summary>
    public sealed class HudTuning
    {
        internal HudTuning(FieldReader r)
        {
            GaugeWidthPx = r.Float("gaugeWidthPx", 8f, 100f, "Breite der Balken über einem Bruder");
            GaugeHeightPx = r.Float("gaugeHeightPx", 2f, 20f, "Höhe dieser Balken");
            ReloadGaugeRisePx = r.Float("reloadGaugeRisePx", 42f, 200f, "so hoch über den Füßen steht der Nachladebalken");
            ChargeGaugeRisePx = r.Float("chargeGaugeRisePx", 42f, 200f, "so hoch steht der Balken für Ladung und Hitze");
            HeatGaugeFrom = r.Float("heatGaugeFrom", 0f, 1f, "ab diesem Anteil ist Hitze zu sehen");
            StationTipRangePx = r.Float("stationTipRangePx", 0f, 2000f, "so nah an Bar, Doc oder Händler kommt einmal je Lauf ein Tipp");
            SuspicionPauseSeconds = r.Float("suspicionPauseSeconds", 0f, 600f,
                "Mindestabstand zweier Meldungen über einen bloßen Verdacht");
            AttackReasonPauseSeconds = r.Float("attackReasonPauseSeconds", 0f, 600f,
                "Mindestabstand zweier Meldungen, warum dieselbe Seite angreift");
            HeldBackSeconds = r.Float("heldBackSeconds", 0f, 5f, "so lange zeigt ein Pfeil zum Bruder, wenn die Leine bremst");
            WitnessSeconds = r.Float("witnessSeconds", 0f, 10f, "so lange steht über dem Zeugen, dass er die Tat meldet");
            NearbyPx = r.Float("nearbyPx", 0f, 1000f, "so nah heißt es ganz in der Nähe statt einer Himmelsrichtung");
            BannerSeconds = r.Float("bannerSeconds", 0.5f, 20f, "so lange steht das Schild zu Beginn einer Ebene");
            LineSeconds = r.Float("lineSeconds", 0.2f, 20f, "so lange steht die Zeile über dem Kasten eines Bruders");
            SplitNameSeconds = r.Float("splitNameSeconds", 0f, 20f, "so lange stehen nach dem Teilen die Namen über den Hälften");
            ZoomLabelSeconds = r.Float("zoomLabelSeconds", 0f, 20f, "so lange steht die Zoomstufe nach dem Ändern");
            LowHealthPulseSeconds = r.Float("lowHealthPulseSeconds", 0.2f, 20f, "Dauer eines Pulses der Lebensfarbe bei wenig Leben");
        }

        public float GaugeWidthPx { get; }
        public float GaugeHeightPx { get; }
        public float ReloadGaugeRisePx { get; }
        public float ChargeGaugeRisePx { get; }
        public float HeatGaugeFrom { get; }
        public float StationTipRangePx { get; }
        public float SuspicionPauseSeconds { get; }
        public float AttackReasonPauseSeconds { get; }
        public float HeldBackSeconds { get; }
        public float WitnessSeconds { get; }
        public float NearbyPx { get; }
        public float BannerSeconds { get; }
        public float LineSeconds { get; }
        public float SplitNameSeconds { get; }
        public float ZoomLabelSeconds { get; }
        public float LowHealthPulseSeconds { get; }
    }
}
