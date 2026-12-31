using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Beschreibt einen Kampfabschnitt eines Bosses: ab welchem Leben er gilt und welche Angriffe er kennt.</summary>
    public sealed class BossPhaseDef
    {
        internal BossPhaseDef(DefReader reader, FieldReader r)
        {
            FromHealthFraction = r.Float("fromHealthFraction", 0.05f, 1f, "gilt, sobald das Leben auf diesen Anteil fällt");
            DamageFactor = r.Float("damageFactor", 1f, 2f, "Faktor auf den Schaden aller Angriffe");
            Notice = r.KeyOr("notice", ContentKinds.Texts, "", "Meldung beim Beginn der Phase");
            Attacks = reader.BlocksOf(r, "attacks", BlockFamily.BossAttack, 2, 8, "Angriffe dieser Phase");
        }

        public float FromHealthFraction { get; }
        public float DamageFactor { get; }
        public string Notice { get; }
        public IReadOnlyList<BlockSpec> Attacks { get; }
    }

    /// <summary>Beschreibt Helfer, die ein Boss bei einem bestimmten Leben ruft.</summary>
    public sealed class BossSummonDef
    {
        internal BossSummonDef(FieldReader r)
        {
            AtHealthFraction = r.Float("atHealthFraction", 0.05f, 0.95f, "Lebensanteil, bei dem gerufen wird");
            Enemies = r.KeyList("enemies", ContentKinds.Enemies, 1, 4, "Arten der Helfer, reihum");
            CountSolo = r.Int("countSolo", 1, 8, "Helfer für einen Bruder");
            CountCoop = r.Int("countCoop", 1, 8, "Helfer für zwei Brüder");
            StunSeconds = r.Float("stunSeconds", 0f, 5f, "so lange stehen die Helfer nach der Ankunft still");
            HealthFactor = r.FloatOr("healthFactor", 0.5f, 3f, 1f, "Lebensfaktor der Helfer");
            BossDamageTakenFactor = r.FloatOr("bossDamageTakenFactor", 0f, 1f, 1f, "Schaden am Boss, solange Helfer leben");
            EndNotice = r.KeyOr("endNotice", ContentKinds.Texts, "", "Meldung, wenn der letzte schützende Helfer gefallen ist");
        }

        public float AtHealthFraction { get; }
        public IReadOnlyList<string> Enemies { get; }
        public int CountSolo { get; }
        public int CountCoop { get; }
        public float StunSeconds { get; }
        public float HealthFactor { get; }
        public float BossDamageTakenFactor { get; }
        public string EndNotice { get; }
    }

    /// <summary>Beschreibt einen Boss mit Phasen, angesagten Angriffen und Helfern.</summary>
    public sealed class BossDef : Def
    {
        public BossDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Spiel");
            Character = r.Key("character", ContentKinds.Characters, "Figurensatz");
            Health = r.Float("health", 100f, 20000f, "Leben ohne Zuschläge");
            SpeedPxPerSecond = r.Float("speedPxPerSecond", 20f, 300f, "Grundtempo");
            RadiusPx = r.Float("radiusPx", 10f, 80f, "Körperradius");
            Body = r.Enum<BodyKind>("body", "Körperart für die Schadensmatrix");
            Faction = r.Enum<Faction>("faction", "Seite");
            SightPx = r.Float("sightPx", 50f, 2000f, "Sichtweite");
            WakePx = r.Float("wakePx", 50f, 2000f, "erwacht, wenn ein Bruder mit Sichtlinie so nah ist");
            CreditsMin = r.Int("creditsMin", 0, 1000, "wenigste Credits beim Tod");
            CreditsMax = r.Int("creditsMax", 0, 1000, "meiste Credits beim Tod");
            TouchDamage = r.Float("touchDamage", 0f, 100f, "Schaden bei Berührung außerhalb der Erholung");
            TouchPauseSeconds = r.Float("touchPauseSeconds", 0.1f, 5f, "Mindestabstand zweier Berührungsschäden je Bruder");
            FirstAttackSeconds = r.Float("firstAttackSeconds", 0f, 10f, "Zeit vom Erwachen bis zum ersten Angriff");
            ApproachSeconds = r.Float("approachSeconds", 0f, 5f, "Annäherung zwischen Erholung und nächster Ansage");
            ApproachUntilPx = r.Float("approachUntilPx", 0f, 500f, "nähert sich, bis der Abstand so klein ist");
            RoarSound = r.Key("roarSound", ContentKinds.Sounds, "Klang beim Ansagen großer Angriffe");
            DeathSound = r.Key("deathSound", ContentKinds.Sounds, "Klang beim Tod");
            Phases = ReadPhases(reader);
            Summons = ReadSummons(r);
            RollAnswer = r.Has("rollAnswer")
                ? reader.BlocksOf(r, "rollAnswer", BlockFamily.BossAttack, 1, 1, "Antwort mit Ansage, wenn ein Bruder in ihn hineinrollt")
                : System.Array.Empty<BlockSpec>();
        }

        public string Name { get; }
        public string Character { get; }
        public float Health { get; }
        public float SpeedPxPerSecond { get; }
        public float RadiusPx { get; }
        public BodyKind Body { get; }
        public Faction Faction { get; }
        public float SightPx { get; }
        public float WakePx { get; }
        public int CreditsMin { get; }
        public int CreditsMax { get; }
        public float TouchDamage { get; }
        public float TouchPauseSeconds { get; }
        public float FirstAttackSeconds { get; }
        public float ApproachSeconds { get; }
        public float ApproachUntilPx { get; }
        public string RoarSound { get; }
        public string DeathSound { get; }

        /// <summary>Absteigend nach Lebensanteil; die erste beginnt bei 1.</summary>
        public IReadOnlyList<BossPhaseDef> Phases { get; }

        public IReadOnlyList<BossSummonDef> Summons { get; }

        /// <summary>Ein Angriff, mit dem er antwortet, wenn jemand durch ihn hindurch will; leer ohne.</summary>
        public IReadOnlyList<BlockSpec> RollAnswer { get; }

        private static IReadOnlyList<BossPhaseDef> ReadPhases(DefReader reader)
        {
            var phases = new List<BossPhaseDef>();
            foreach (FieldReader phase in reader.Fields.ObjectList("phases", 1, 5, "Kampfabschnitte, absteigend nach Leben"))
            {
                phases.Add(new BossPhaseDef(reader, phase));
            }

            return phases;
        }

        private static IReadOnlyList<BossSummonDef> ReadSummons(FieldReader r)
        {
            var summons = new List<BossSummonDef>();
            foreach (FieldReader summon in r.ObjectListOrEmpty("summons", 5, "Helfer, die der Boss ruft"))
            {
                summons.Add(new BossSummonDef(summon));
            }

            return summons;
        }
    }
}
