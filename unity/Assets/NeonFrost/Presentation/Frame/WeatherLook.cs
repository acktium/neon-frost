using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>Nennt die auffälligste Wetterschicht einer Ansicht.</summary>
    public enum WeatherKind
    {
        None,
        Snow,

        /// <summary>Dichter, schneller Schnee.</summary>
        Blizzard,

        Rain,
        Fog
    }

    /// <summary>
    /// Beschreibt das Wetter einer Ansicht für ein Bild. Dächer und Innenräume stehen nicht darin: Steht der Bruder der
    /// Ansicht drinnen, ist Strength schon 0.
    /// </summary>
    public struct WeatherLook
    {
        public WeatherKind Kind;

        /// <summary>0 nichts, 1 volle Stärke; schon weich überblendet.</summary>
        public float Strength;

        /// <summary>Nebel 0 bis 1, in Böen dichter. Er hängt an der Welt; nahe den Brüdern ist er dünner.</summary>
        public float Fog;

        /// <summary>Wolken 0 bis 1. Ihre Schatten stehen schon als Bilder im Plan (Schicht Weather).</summary>
        public float Clouds;

        /// <summary>Windrichtung mit Stärke: Länge 0 (still) bis 1, x nach rechts, y nach unten.</summary>
        public Vec2 Wind;

        /// <summary>Schneefall 0 bis 1 für diese Ansicht.</summary>
        public float Snow;

        /// <summary>Regen 0 bis 1 für diese Ansicht; darf mit Schnee zusammenfallen, während das Wetter wechselt.</summary>
        public float Rain;

        /// <summary>Sturm 0 bis 1: macht beides dichter.</summary>
        public float Storm;

        /// <summary>Sonne 0 bis 1: nimmt dem Bild die kühle Tönung.</summary>
        public float Sun;

        /// <summary>Jahreszeit 0 (Winter) bis 1: nimmt dem Bild ebenfalls die kühle Tönung.</summary>
        public float Warmth;

        /// <summary>Aufgelaufene Fallzeit in Sekunden; im Sturm läuft sie schneller. Mal Tempo ergibt sie den Fallweg.</summary>
        public float FallPhase;

        /// <summary>Aufgelaufene Winddrift, zu lesen wie FallPhase; nach links negativ.</summary>
        public float DriftPhase;

        /// <summary>Orte der beiden Brüder in der Welt: Dort bleibt die Sicht frei. Fehlt einer, stehen beide am selben.</summary>
        public Vec2 FirstBrother;

        public Vec2 SecondBrother;

        /// <summary>Neigung der Regenstriche: Weg nach rechts je Weg nach unten.</summary>
        public float Slant;
    }
}
