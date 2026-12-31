using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält, wann sich das Bild teilt und wieder vereint (W-40). Anteile beziehen sich auf die Bildgröße.
    /// Datei: tuning/split.json.
    /// </summary>
    public sealed class SplitTuning
    {
        internal SplitTuning(FieldReader r)
        {
            SplitWidth = r.Float("splitWidth", 0.1f, 1f, "teilt ab diesem Abstand der Brüder als Anteil der Bildbreite");
            SplitHeight = r.Float("splitHeight", 0.1f, 1f, "teilt ab diesem Abstand als Anteil der Bildhöhe");
            InstantWidth = r.Float("instantWidth", 0.1f, 1f, "teilt ohne Wartezeit ab diesem Anteil der Bildbreite");
            InstantHeight = r.Float("instantHeight", 0.1f, 1f, "teilt ohne Wartezeit ab diesem Anteil der Bildhöhe");
            MergeWidth = r.Float("mergeWidth", 0.05f, 1f, "vereint unter diesem Anteil der Bildbreite");
            MergeHeight = r.Float("mergeHeight", 0.05f, 1f, "vereint unter diesem Anteil der Bildhöhe");
            MinSeconds = r.Float("minSeconds", 0f, 20f, "frühester Wechsel nach dem letzten Wechsel");
            BossMergeSeconds = r.Float("bossMergeSeconds", 0f, 60f, "frühestes Vereinen im Bosskampf");
            SideMinShare = r.Float("sideMinShare", 0f, 1f, "Seitenwechsel erst ab diesem waagerechten Abstand als Anteil der Bildbreite");
            SideMinRatio = r.Float("sideMinRatio", 0f, 5f,
                "Seitenwechsel erst ab diesem Verhältnis von waagerechtem zu senkrechtem Abstand");
        }

        public float SplitWidth { get; }
        public float SplitHeight { get; }
        public float InstantWidth { get; }
        public float InstantHeight { get; }
        public float MergeWidth { get; }
        public float MergeHeight { get; }
        public float MinSeconds { get; }
        public float BossMergeSeconds { get; }
        public float SideMinShare { get; }
        public float SideMinRatio { get; }
    }
}
