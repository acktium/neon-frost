using System;

namespace NeonFrost.Presentation.Camera
{
    /// <summary>Hält die Zahlen der Kamera; Vorgaben sind die Werte der Vorlage. Längen in Weltpixeln, wo nichts anderes steht.</summary>
    public sealed class CameraRules
    {
        private float[] _zoomSteps = { 1f, 1.2f, 1.35f, 1.5f, 1.7f };

        /// <summary>Erlaubte Zoomstufen, aufsteigend; die erste ist zugleich der weiteste Blick.</summary>
        public float[] ZoomSteps
        {
            get => _zoomSteps;
            set
            {
                if (value == null || value.Length == 0)
                {
                    throw new ArgumentException("Die Kamera braucht mindestens eine Zoomstufe.", nameof(value));
                }

                _zoomSteps = value;
            }
        }

        public float DefaultZoom { get; set; } = 1.35f;

        /// <summary>Zoom-Nachführung je Sekunde: kurz nach einem Tastendruck, sonst, und beim Öffnen vor dem Teilen.</summary>
        public float ZoomRateAfterKey { get; set; } = 10f;

        public float ZoomRate { get; set; } = 4.2f;
        public float ZoomOpenRate { get; set; } = 2.6f;
        public float ZoomKeySeconds { get; set; } = 0.45f;

        /// <summary>Anteil des Bildes, den der Abstand der Brüder beim Öffnen des Zooms höchstens füllt.</summary>
        public float FitWidth { get; set; } = 0.60f;

        public float FitHeight { get; set; } = 0.48f;

        /// <summary>Die Kamera zielt auf den Oberkörper, so weit über dem Fußpunkt.</summary>
        public float Lift { get; set; } = 20f;

        /// <summary>Vorlauf des gemeinsamen Bildes: Sekunden Laufweg voraus, mit Deckel.</summary>
        public float LeadSecondsX { get; set; } = 0.11f;

        public float LeadSecondsY { get; set; } = 0.09f;
        public float LeadMaxX { get; set; } = 22f;
        public float LeadMaxY { get; set; } = 16f;

        /// <summary>Vorausblick der eigenen Hälfte in Zielrichtung.</summary>
        public float AimLead { get; set; } = 30f;

        /// <summary>Rest des Abstands nach 1/60 s im gemeinsamen Bild; kleiner heißt schneller.</summary>
        public float SharedKeep { get; set; } = 0.885f;

        /// <summary>Unter diesem Abstand folgt die Kamera langsamer, damit kleine Schritte das Bild nicht rühren.</summary>
        public float CalmDistance { get; set; } = 95f;

        public float CalmMinFactor { get; set; } = 0.22f;

        /// <summary>Rest des Abstands nach 1/60 s in der eigenen Hälfte, je Übergangsoption.</summary>
        public float OwnKeepFast { get; set; } = 0.80f;

        public float OwnKeepNormal { get; set; } = 0.84f;
        public float OwnKeepSlow { get; set; } = 0.88f;

        /// <summary>So weit darf das Bild über die Kartengrenze reichen, in logischen Bildpixeln (Platz für das HUD).</summary>
        public float MarginSide { get; set; } = 16f;

        public float MarginTop { get; set; } = 48f;
        public float MarginBottom { get; set; } = 64f;

        /// <summary>Längere Bilder rechnet die Kamera nur mit dieser Dauer, damit ein Ruckler kein Sprung wird.</summary>
        public float MaxDeltaSeconds { get; set; } = 0.1f;

        public float OwnKeep(BlendSpeed speed)
        {
            return speed == BlendSpeed.Fast ? OwnKeepFast : speed == BlendSpeed.Slow ? OwnKeepSlow : OwnKeepNormal;
        }

        /// <summary>Nächste Zoomstufe: direction +1 näher, -1 weiter; am Anschlag bleibt sie stehen.</summary>
        public float StepZoom(float zoom, int direction)
        {
            int index = Math.Max(0, Math.Min(_zoomSteps.Length - 1, NearestStep(zoom) + direction));
            return _zoomSteps[index];
        }

        /// <summary>Nächste Zoomstufe reihum, nach der nächsten kommt wieder die weiteste.</summary>
        public float CycleZoom(float zoom)
        {
            return _zoomSteps[(NearestStep(zoom) + 1) % _zoomSteps.Length];
        }

        /// <summary>Zoom, der steps Stufen weiter weg liegt; nie näher als zoom selbst.</summary>
        public float ZoomOut(float zoom, int steps)
        {
            return steps <= 0 ? zoom : MathF.Min(zoom, StepZoom(zoom, -steps));
        }

        public float ClampZoom(float zoom)
        {
            return MathF.Max(_zoomSteps[0], MathF.Min(_zoomSteps[_zoomSteps.Length - 1], zoom));
        }

        private int NearestStep(float zoom)
        {
            int best = 0;
            for (int i = 1; i < _zoomSteps.Length; i++)
            {
                if (MathF.Abs(_zoomSteps[i] - zoom) < MathF.Abs(_zoomSteps[best] - zoom))
                {
                    best = i;
                }
            }

            return best;
        }
    }
}
