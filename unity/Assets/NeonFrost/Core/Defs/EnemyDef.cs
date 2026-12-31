using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Beschreibt, wie eine Figur mit ihrer Waffe angreift: angesagt, gebremst und mit festen Pausen (W-10).</summary>
    public sealed class EnemyAttackDef
    {
        internal EnemyAttackDef(FieldReader r)
        {
            Weapon = r.Key("weapon", ContentKinds.Weapons, "Waffe, von der Schaden, Klang und Bild kommen");
            DamageFactor = r.Float("damageFactor", 0.05f, 3f, "Faktor auf den Waffenschaden");
            WindupSeconds = r.Float("windupSeconds", 0.1f, 3f, "sichtbare Ansage vor dem Angriff");
            PauseMinSeconds = r.Float("pauseMinSeconds", 0.3f, 10f, "kürzeste Pause nach einem Angriff");
            PauseMaxSeconds = r.Float("pauseMaxSeconds", 0.3f, 10f, "längste Pause nach einem Angriff");
            Shot = r.ObjectOrNull("shot", "Geschosse in Gegnerhand; fehlt bei Nahkämpfern") is FieldReader shot
                ? new EnemyShotDef(shot)
                : null;
        }

        public string Weapon { get; }
        public float DamageFactor { get; }
        public float WindupSeconds { get; }
        public float PauseMinSeconds { get; }
        public float PauseMaxSeconds { get; }

        /// <summary>null bei Nahkämpfern.</summary>
        public EnemyShotDef Shot { get; }
    }

    /// <summary>Hält die gebremsten Geschosswerte einer Waffe in Gegnerhand.</summary>
    public sealed class EnemyShotDef
    {
        internal EnemyShotDef(FieldReader r)
        {
            ProjectileSpeedPxPerSecond = r.Float("projectileSpeedPxPerSecond", 50f, 1000f, "Tempo der Kugeln");
            ProjectileRangePx = r.Float("projectileRangePx", 50f, 2000f, "Flugweite der Kugeln");
            ProjectilesPerShot = r.Int("projectilesPerShot", 1, 8, "Kugeln je Schuss");
            SpreadDegrees = r.Float("spreadDegrees", 0f, 45f, "Streuung nach jeder Seite");
        }

        public float ProjectileSpeedPxPerSecond { get; }
        public float ProjectileRangePx { get; }
        public int ProjectilesPerShot { get; }
        public float SpreadDegrees { get; }
    }

    /// <summary>Beschreibt eine Figur, die kein Bruder und kein Boss ist: Gegner, Polizei, Passanten, Händler.</summary>
    public sealed class EnemyDef : Def
    {
        public EnemyDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Spiel");
            Characters = r.KeyList("characters", ContentKinds.Characters, 1, 12, "Figurensätze; je Figur wird einer gewählt");
            Health = r.Float("health", 1f, 1000f, "Leben auf Ebene 1 ohne Zuschläge");
            SpeedPxPerSecond = r.Float("speedPxPerSecond", 20f, 300f, "Grundtempo");
            RadiusPx = r.Float("radiusPx", 6f, 30f, "Körperradius");
            Scale = r.FloatOr("scale", 0.3f, 2f, 1f, "Größe der Zeichnung");
            Body = r.Enum<BodyKind>("body", "Körperart für die Schadensmatrix");
            Faction = r.Enum<Faction>("faction", "Seite");
            SightPx = r.Float("sightPx", 50f, 1000f, "Sichtweite");
            CreditsMin = r.Int("creditsMin", 0, 500, "wenigste Credits beim Tod");
            CreditsMax = r.Int("creditsMax", 0, 500, "meiste Credits beim Tod");
            IsFlying = r.BoolOr("flying", false, "schwebt über Props");
            CanBeElite = r.BoolOr("canBeElite", false, "kann auf späten Ebenen beim Bau der Ebene ein Affix bekommen");
            DeathSound = r.Key("deathSound", ContentKinds.Sounds, "Klang beim Tod");
            Barks = r.KeyOr("barks", ContentKinds.Texts, "", "Sprüche dieser Figur");
            Brain = reader.Block("brain", BlockFamily.Brain, "Verhalten");
            Attack = r.ObjectOrNull("attack", "Angriff; fehlt bei Unbewaffneten") is FieldReader attack
                ? new EnemyAttackDef(attack)
                : null;
        }

        public string Name { get; }
        public IReadOnlyList<string> Characters { get; }
        public float Health { get; }
        public float SpeedPxPerSecond { get; }
        public float RadiusPx { get; }
        public float Scale { get; }
        public BodyKind Body { get; }
        public Faction Faction { get; }
        public float SightPx { get; }
        public int CreditsMin { get; }
        public int CreditsMax { get; }
        public bool IsFlying { get; }
        public bool CanBeElite { get; }
        public string DeathSound { get; }
        public string Barks { get; }
        public BlockSpec Brain { get; }

        /// <summary>null bei Unbewaffneten.</summary>
        public EnemyAttackDef Attack { get; }
    }
}
