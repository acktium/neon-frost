using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Gibt den Malern alles in die Hand, was für eine Ansicht gilt: Ebene, Ausschnitt, Zwischenzeit, Leinwand.</summary>
    internal sealed class PaintScene
    {
        public ViewCanvas Canvas { get; } = new ViewCanvas();
        public FloorState Floor { get; private set; }

        /// <summary>Welche Häuser gerade zu sind; gilt für alle Ansichten.</summary>
        public RoofStates Roofs { get; set; }

        /// <summary>Sichtbarer Ausschnitt in Weltpixeln.</summary>
        public RectF Seen { get; private set; }

        /// <summary>Sichtbarer Ausschnitt plus Rand: Was außerhalb steht, kann nicht ins Bild ragen.</summary>
        public RectF Reach { get; private set; }

        /// <summary>Anteil zwischen vorletztem (0) und letztem Schritt (1).</summary>
        public float Alpha { get; private set; }

        /// <summary>Sekunden seit Beginn der Ebene für Bewegungen am Bild; steht in der Pause still.</summary>
        public float Time { get; private set; }

        public void Begin(FloorState floor, RectF seen, RectF reach, float alpha, float time)
        {
            Floor = floor;
            Seen = seen;
            Reach = reach;
            Alpha = alpha;
            Time = time;
            Canvas.Clear();
        }

        /// <summary>Ort zwischen den letzten beiden Schritten.</summary>
        public Vec2 Between(Vec2 previous, Vec2 current)
        {
            return Vec2.Lerp(previous, current, Alpha);
        }
    }
}
