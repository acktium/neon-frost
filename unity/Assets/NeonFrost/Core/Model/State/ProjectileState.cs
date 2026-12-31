using System.Collections.Generic;
using NeonFrost.Core.Defs;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält alles, was ein Geschoss für seinen Weg und seinen Einschlag mit sich trägt.</summary>
    public sealed class ProjectileState
    {
        internal readonly List<int> HitList = new List<int>();

        /// <summary>Kennung des Schützen (Figur oder Geschütz).</summary>
        public int SourceId { get; internal set; }

        public SourceSide Side { get; internal set; }

        /// <summary>Waffe, aus der es kam; null bei geworfenen Items, Fähigkeiten, Geschützen und Bossangriffen.</summary>
        public WeaponDef Weapon { get; internal set; }

        /// <summary>Grundschaden je Treffer ohne Angriffsboni.</summary>
        public float Damage { get; internal set; }

        public DamageType DamageType { get; internal set; }

        /// <summary>Produkt aller Angriffsboni beim Abschuss, noch ohne Deckel.</summary>
        public float BonusFactor { get; internal set; } = 1f;

        public bool IsCrit { get; internal set; }

        /// <summary>Überraschungsfaktor aus der Tarnung beim Abschuss; 1 ohne Tarnung.</summary>
        public float AmbushFactor { get; internal set; } = 1f;

        public float KnockbackPxPerSecond { get; internal set; }

        /// <summary>Restliche Flugweite in Pixeln; bei 0 verschwindet es.</summary>
        public float RangeLeft { get; internal set; }

        /// <summary>Volle Flugweite in Pixeln, für den Abfall des Schadens.</summary>
        public float RangeTotal { get; internal set; }

        /// <summary>Schadensfaktor am Ende der Flugweite; 1 heißt: überall gleich stark.</summary>
        public float FarDamageFactor { get; internal set; } = 1f;

        /// <summary>Restzeit bis zur Zündung in Sekunden; 0 oder weniger heißt: hat keinen Zünder.</summary>
        public float FuseLeft { get; internal set; }

        /// <summary>Volle Zünderzeit in Sekunden, damit die Darstellung den Bogen zeichnen kann; 0 ohne Zünder.</summary>
        public float FuseTotal { get; internal set; }

        /// <summary>Geworfen: fliegt im Bogen über Figuren hinweg, wird langsamer und beschädigt beim Abprallen nichts.</summary>
        public bool IsLobbed { get; internal set; }

        /// <summary>Flamme: Türen halten stand, Brennbares geht schneller kaputt.</summary>
        public bool IsFlame { get; internal set; }

        /// <summary>Hörweite des Aufpralls in Pixeln; 0 heißt: still. Nur die Ablenkung lärmt.</summary>
        public float ImpactNoiseRadiusPx { get; internal set; }

        public int BouncesLeft { get; internal set; }

        /// <summary>Restliche Figuren, die es treffen kann, bevor es verschwindet; ohne Durchschlag 1.</summary>
        public int TargetsLeft { get; internal set; } = 1;

        /// <summary>Wurde von einer Klinge oder Rolle zurückgeworfen.</summary>
        public bool IsDeflected { get; internal set; }

        /// <summary>Kennungen der schon getroffenen Figuren: Jede wird höchstens einmal getroffen.</summary>
        public IReadOnlyList<int> HitIds => HitList;
    }
}
