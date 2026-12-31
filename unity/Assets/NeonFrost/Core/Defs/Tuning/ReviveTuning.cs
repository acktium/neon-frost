using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Niedergang, Aufhelfen und Klon-Chip. Datei: tuning/revive.json.</summary>
    public sealed class ReviveTuning
    {
        internal ReviveTuning(FieldReader r)
        {
            ReviveSeconds = r.Float("reviveSeconds", 0.2f, 10f, "so lange dauert Aufhelfen");
            ReviveRangePx = r.Float("reviveRangePx", 20f, 300f, "größter Abstand beim Aufhelfen");
            ReviveHealthFraction = r.Float("reviveHealthFraction", 0.05f, 1f, "Lebensanteil nach dem Aufhelfen");
            ReviveInvulnerableSeconds = r.Float("reviveInvulnerableSeconds", 0f, 10f, "Unverwundbarkeit nach dem Aufhelfen");
            ChipDelaySeconds = r.Float("chipDelaySeconds", 0f, 10f, "Zeit vom Niedergang beider bis zum Klon-Chip");
            ChipHealthFraction = r.Float("chipHealthFraction", 0.05f, 1f, "Lebensanteil nach einem Klon-Chip");
            ChipInvulnerableSeconds = r.Float("chipInvulnerableSeconds", 0f, 10f, "Unverwundbarkeit nach einem Klon-Chip");
            ChipPushRadiusPx = r.Float("chipPushRadiusPx", 0f, 600f, "so weit stößt ein Klon-Chip Gegner weg");
            ChipPushPxPerSecond = r.Float("chipPushPxPerSecond", 0f, 2000f, "Stoß eines Klon-Chips");
            ChipStunSeconds = r.Float("chipStunSeconds", 0f, 10f, "Betäubung der weggestoßenen Gegner");
            SetbackHealthFraction = r.Float("setbackHealthFraction", 0.05f, 1f, "Lebensanteil nach einem Rückfall");
            SetbackCreditsFraction = r.Float("setbackCreditsFraction", 0f, 1f, "Anteil der Credits, der nach einem Rückfall bleibt");
            SetbackInvulnerableSeconds = r.Float("setbackInvulnerableSeconds", 0f, 10f, "Unverwundbarkeit nach einem Rückfall");
        }

        public float ReviveSeconds { get; }
        public float ReviveRangePx { get; }
        public float ReviveHealthFraction { get; }
        public float ReviveInvulnerableSeconds { get; }
        public float ChipDelaySeconds { get; }
        public float ChipHealthFraction { get; }
        public float ChipInvulnerableSeconds { get; }
        public float ChipPushRadiusPx { get; }
        public float ChipPushPxPerSecond { get; }
        public float ChipStunSeconds { get; }
        public float SetbackHealthFraction { get; }
        public float SetbackCreditsFraction { get; }
        public float SetbackInvulnerableSeconds { get; }
    }
}
