using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt, auf welcher Seite die Quelle eines Schadens steht; das bleibt gültig, auch wenn die Quelle schon weg ist.</summary>
    public enum SourceSide
    {
        /// <summary>Umwelt: Fässer, Blitz, herrenloses Feuer.</summary>
        World,

        /// <summary>Ein Bruder.</summary>
        Brother,

        /// <summary>Verbündete der Brüder: Söldner, übernommene Roboter und Geschütze, Rentier.</summary>
        Ally,

        /// <summary>Alle übrigen Figuren und Geschütze.</summary>
        Npc
    }

    /// <summary>
    /// Beschreibt ein fliegendes Geschoss. Es trägt alles selbst, was sein Einschlag braucht: Waffe, Schaden, Krit, Herkunft.
    /// Ein Waffenwechsel oder der Tod des Schützen ändert es nicht mehr. Ort ist der Punkt am Boden unter dem Geschoss.
    /// </summary>
    public sealed class Projectile
    {
        internal Projectile(int id)
        {
            Id = id;
        }

        public int Id { get; }
        public Vec2 Pos { get; internal set; }
        public Vec2 PrevPos { get; internal set; }

        /// <summary>Flugrichtung und Tempo in Pixel je Sekunde.</summary>
        public Vec2 Velocity { get; internal set; }

        public float Radius { get; internal set; }

        /// <summary>Bild des Geschosses.</summary>
        public string Sprite { get; internal set; } = "";

        /// <summary>Farbe der Leuchtspur.</summary>
        public ColorRgb Color { get; internal set; }

        public ProjectileState State { get; } = new ProjectileState();
        public bool Removed { get; internal set; }
    }
}
