using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Lichtschalter, Dunkelheit und die Spur einer gelöschten Lampe. Datei: tuning/lamps.json.</summary>
    public sealed class LampTuning
    {
        internal LampTuning(FieldReader r)
        {
            RangePx = r.Float("rangePx", 10f, 200f, "Reichweite bis zur Kante der Lampe");
            SwitchNoiseRadiusPx = r.Float("switchNoiseRadiusPx", 0f, 1000f, "Hörweite des Schalters; Gegner drehen nur den Kopf");
            BreakNoiseRadiusPx = r.Float("breakNoiseRadiusPx", 0f, 2000f, "Hörweite einer zerschossenen Lampe; Gegner sehen nach");
            AmbientLight = r.Float("ambientLight", 0f, 1f, "Resthelligkeit ohne jede Lampe");
            DarkLight = r.Float("darkLight", 0f, 1f, "bis zu dieser Helligkeit gilt es als ganz dunkel");
            NeutralLight = r.Float("neutralLight", 0f, 1f, "ab dieser Helligkeit hilft die Dunkelheit nicht mehr");
            DarkSightFactor = r.Float("darkSightFactor", 0.1f, 1f, "Sichtweitenfaktor gegen einen Bruder im Dunkeln");
            DarkDetectFactor = r.Float("darkDetectFactor", 1f, 10f, "Zeitfaktor bis zur Erkennung im Dunkeln");
            FireLightPx = r.Float("fireLightPx", 0f, 1000f, "so weit über seinen Rand hinaus leuchtet ein Feuer");
            FireLight = r.Float("fireLight", 0f, 1f, "Helligkeit mitten im Feuer");
            TraceSeconds = r.Float("traceSeconds", 0f, 600f, "so lange fällt eine gelöschte Lampe auf");
            TraceSightPx = r.Float("traceSightPx", 0f, 2000f, "aus dieser Entfernung");
            TraceDetectSeconds = r.Float("traceDetectSeconds", 0.1f, 60f, "so lange muss ein Gegner hinsehen");
            TraceDecaySeconds = r.Float("traceDecaySeconds", 0.1f, 60f, "Zeit, bis er es wieder vergisst");
            TraceSearchSeconds = r.Float("traceSearchSeconds", 0f, 120f, "so lange sucht er dort");
            RelightRangePx = r.Float("relightRangePx", 0f, 500f, "so nah schaltet er sie wieder ein");
        }

        public float RangePx { get; }
        public float SwitchNoiseRadiusPx { get; }
        public float BreakNoiseRadiusPx { get; }
        public float AmbientLight { get; }
        public float DarkLight { get; }
        public float NeutralLight { get; }
        public float DarkSightFactor { get; }
        public float DarkDetectFactor { get; }
        public float FireLightPx { get; }
        public float FireLight { get; }
        public float TraceSeconds { get; }
        public float TraceSightPx { get; }
        public float TraceDetectSeconds { get; }
        public float TraceDecaySeconds { get; }
        public float TraceSearchSeconds { get; }
        public float RelightRangePx { get; }
    }
}
