using NeonFrost.Core.Defs;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält Uhr, Schaden und Herkunft einer Wirkfläche.</summary>
    public sealed class ZoneState
    {
        public int SourceId { get; internal set; }
        public SourceSide Side { get; internal set; }

        /// <summary>Waffe, deren Einschlag sie ausgelöst hat; sonst null.</summary>
        public WeaponDef Weapon { get; internal set; }

        /// <summary>Restliche Sekunden, die ein Feuer brennt.</summary>
        public float SecondsLeft { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Schadenstakt eines Feuers.</summary>
        public float TickLeft { get; internal set; }

        /// <summary>Sekunden bis zum Einschlag; 0 heißt: in diesem Schritt.</summary>
        public float FuseLeft { get; internal set; }

        /// <summary>Volle Zünderzeit in Sekunden, damit die Ansage ihren Fortschritt zeichnen kann.</summary>
        public float FuseTotal { get; internal set; }

        /// <summary>Schaden in der Mitte (Einschlag) oder je Takt (Feuer).</summary>
        public float Damage { get; internal set; }

        /// <summary>Rückstoß in der Mitte in Pixel je Sekunde.</summary>
        public float KnockbackPxPerSecond { get; internal set; }

        /// <summary>Falsch bei Einschlägen, die Wände und Props verschonen (Boss-Geschenke).</summary>
        public bool DamagesWorld { get; internal set; } = true;

        /// <summary>Falsch bei Explosionen, die Props treffen, aber Wände und Türen stehen lassen.</summary>
        public bool DamagesTiles { get; internal set; } = true;

        /// <summary>Überraschungsfaktor des Angreifers; 0 oder 1 ohne.</summary>
        public float AmbushFactor { get; internal set; }
    }
}
