using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Zoom, Nachlauf und Vorausschau der Kamera. Datei: tuning/camera.json.</summary>
    public sealed class CameraTuning
    {
        internal CameraTuning(FieldReader r)
        {
            FitWidth = r.Float("fitWidth", 0.1f, 1f, "beide Brüder passen in diesen Anteil der Bildbreite");
            FitHeight = r.Float("fitHeight", 0.1f, 1f, "beide Brüder passen in diesen Anteil der Bildhöhe");
            ZoomRate = r.Float("zoomRate", 0.1f, 40f, "Annäherung an den Wunschzoom je Sekunde");
            ZoomOpenRate = r.Float("zoomOpenRate", 0.1f, 40f, "Annäherung je Sekunde, wenn die gemeinsame Kamera aufzieht");
            ZoomRateAfterKey = r.Float("zoomRateAfterKey", 0.1f, 40f, "Annäherung je Sekunde nach einem Tastendruck");
            ZoomKeySeconds = r.Float("zoomKeySeconds", 0f, 5f, "so lange gilt das schnelle Zoomen nach einem Tastendruck");
            LiftPx = r.Float("liftPx", 0f, 200f, "Bildmitte liegt so weit über den Füßen");
            LeadSecondsX = r.Float("leadSecondsX", 0f, 1f, "waagerechte Vorausschau als Laufzeit");
            LeadSecondsY = r.Float("leadSecondsY", 0f, 1f, "senkrechte Vorausschau als Laufzeit");
            LeadMaxXPx = r.Float("leadMaxXPx", 0f, 300f, "größte waagerechte Vorausschau");
            LeadMaxYPx = r.Float("leadMaxYPx", 0f, 300f, "größte senkrechte Vorausschau");
            AimLeadPx = r.Float("aimLeadPx", 0f, 300f, "Vorausschau in Zielrichtung");
            SharedKeep = r.Float("sharedKeep", 0f, 1f, "Restabstand der gemeinsamen Kamera je Schritt von einem Sechzigstel");
            OwnKeepFast = r.Float("ownKeepFast", 0f, 1f, "Restabstand der eigenen Kamera bei schnellem Übergang");
            OwnKeepNormal = r.Float("ownKeepNormal", 0f, 1f, "Restabstand der eigenen Kamera bei normalem Übergang");
            OwnKeepSlow = r.Float("ownKeepSlow", 0f, 1f, "Restabstand der eigenen Kamera bei sanftem Übergang");
            CalmDistancePx = r.Float("calmDistancePx", 1f, 500f, "unter diesem Restabstand bremst die Kamera weich");
            CalmMinFactor = r.Float("calmMinFactor", 0f, 1f, "kleinster Tempofaktor dabei");
            MarginSidePx = r.Float("marginSidePx", 0f, 300f, "Rand links und rechts der Karte");
            MarginTopPx = r.Float("marginTopPx", 0f, 300f, "Rand über der Karte");
            MarginBottomPx = r.Float("marginBottomPx", 0f, 300f, "Rand unter der Karte");
            MaxFrameSeconds = r.Float("maxFrameSeconds", 0.02f, 1f, "längere Bilder rechnet die Kamera nur mit dieser Dauer");
        }

        public float FitWidth { get; }
        public float FitHeight { get; }
        public float ZoomRate { get; }
        public float ZoomOpenRate { get; }
        public float ZoomRateAfterKey { get; }
        public float ZoomKeySeconds { get; }
        public float LiftPx { get; }
        public float LeadSecondsX { get; }
        public float LeadSecondsY { get; }
        public float LeadMaxXPx { get; }
        public float LeadMaxYPx { get; }
        public float AimLeadPx { get; }
        public float SharedKeep { get; }
        public float OwnKeepFast { get; }
        public float OwnKeepNormal { get; }
        public float OwnKeepSlow { get; }
        public float CalmDistancePx { get; }
        public float CalmMinFactor { get; }
        public float MarginSidePx { get; }
        public float MarginTopPx { get; }
        public float MarginBottomPx { get; }
        public float MaxFrameSeconds { get; }
    }
}
