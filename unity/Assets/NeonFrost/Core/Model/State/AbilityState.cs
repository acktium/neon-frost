using System.Collections.Generic;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt die vier Hacks des Netzläufers in der Reihenfolge des Durchschaltens.</summary>
    public enum HackProgram
    {
        /// <summary>Übernahme: Technik kämpft für die Brüder oder gibt ihre Beute her.</summary>
        Takeover,

        /// <summary>Kurzschluss: betäubt, schaltet ab.</summary>
        Short,

        /// <summary>Überhitzung: brennt und zerstört, oft mit Alarm oder Lärm.</summary>
        Overheat,

        /// <summary>Systemreset: betäubt lange, schaltet lange ab.</summary>
        Reset
    }

    /// <summary>Nennt, was der Fernhack treffen kann.</summary>
    public enum HackTargetKind
    {
        None,

        /// <summary>Ungepanzerter Mensch.</summary>
        Person,

        /// <summary>Gepanzerter Mensch.</summary>
        Armored,

        Psycho,
        Boss,

        /// <summary>Roboter, den die Übernahme zum Verbündeten macht.</summary>
        Robot,

        Turret,
        Camera,
        Door,
        Safe,
        Terminal,
        Atm,
        Vending,
        Generator,
        Mainframe
    }

    /// <summary>Hält einen geworfenen Gegenstand, bis er landet.</summary>
    public sealed class ThrownObject
    {
        internal ThrownObject(Projectile projectile, Abilities.IThrownEffect effect)
        {
            Projectile = projectile;
            Effect = effect;
        }

        public Projectile Projectile { get; }

        internal Abilities.IThrownEffect Effect { get; }
    }

    /// <summary>Hält die Klassenfähigkeit eines Bruders: Abklingzeit, laufende Wirkung und Hack-Speicher.</summary>
    public sealed class AbilityState
    {
        internal readonly List<int> HitList = new List<int>();
        internal readonly List<ThrownObject> ThrownList = new List<ThrownObject>();

        /// <summary>Sekunden, bis sie wieder bereit ist. Läuft nur an, wenn die Fähigkeit wirklich gewirkt hat.</summary>
        public float CooldownLeft { get; internal set; }

        /// <summary>Volle Abklingzeit in Sekunden, für die Anzeige.</summary>
        public float CooldownTotal { get; internal set; }

        /// <summary>Restzeit der laufenden Wirkung in Sekunden: Rammbock.</summary>
        public float ActiveLeft { get; internal set; }

        /// <summary>Feste Richtung der laufenden Wirkung, Länge 1.</summary>
        public Vec2 Direction { get; internal set; }

        /// <summary>Wen die laufende Wirkung schon getroffen hat: Der Rammbock trifft jeden nur einmal.</summary>
        public IReadOnlyList<int> HitIds => HitList;

        /// <summary>Granaten, Flaschen und Geschenke dieses Bruders in der Luft, auch aus Items.</summary>
        public IReadOnlyList<ThrownObject> Thrown => ThrownList;

        /// <summary>Restzeit der Tarnung in Sekunden.</summary>
        public float CloakLeft { get; internal set; }

        /// <summary>Überraschungsfaktor des ersten Angriffs aus der Tarnung; 1 ohne Tarnung.</summary>
        public float AmbushFactor { get; internal set; } = 1f;

        /// <summary>Tempofaktor der Tarnung; 1 ohne.</summary>
        public float CloakSpeedFactor { get; internal set; } = 1f;

        /// <summary>Hack-Speicher (RAM) des Netzläufers.</summary>
        public float Memory { get; internal set; }

        public float MemoryMax { get; internal set; }

        /// <summary>Gewählter Hack des Netzläufers; bleibt über die Ebenen.</summary>
        public HackProgram HackProgram { get; internal set; }

        /// <summary>Art des Ziels, das der Fernhack jetzt träfe; None ohne Ziel. Für die Klammer im Bild.</summary>
        public HackTargetKind HackKind { get; internal set; }

        /// <summary>Kennung dieses Ziels: Figur, Prop oder Tür; 0 ohne.</summary>
        public int HackTargetId { get; internal set; }

        /// <summary>Ort dieses Ziels in Weltpixeln.</summary>
        public Vec2 HackPos { get; internal set; }

        /// <summary>Was es an Speicher kostet.</summary>
        public float HackCost { get; internal set; }

        /// <summary>Wahr, wenn der gewählte Hack dort Alarm auslöst oder Krach macht.</summary>
        public bool IsHackRisky { get; internal set; }

        /// <summary>Restliche Sekunden, in denen ein Gegner die Fähigkeit sperrt.</summary>
        public float JamLeft { get; internal set; }

        public bool IsCloaked => CloakLeft > 0f;
    }
}
