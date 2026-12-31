using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Hält je Bruder ein Bild oder einen Figurensatz.</summary>
    public sealed class PerBrother
    {
        internal PerBrother(FieldReader r, string targetKind, string description)
        {
            Big = r.Key("big", targetKind, description + " für Kai");
            Small = r.Key("small", targetKind, description + " für Milo");
        }

        public string Big { get; }
        public string Small { get; }
    }

    /// <summary>Beschreibt eine spielbare Klasse: Grundwerte, Startausrüstung, Fähigkeit und Dauerwirkungen.</summary>
    public sealed class ClassDef : Def
    {
        public ClassDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Spiel");
            IsHidden = r.BoolOr("hidden", false, "Geheimklasse, die in der Auswahl fehlt");
            Order = r.Int("order", 0, 50, "Platz in der Auswahl");
            Health = r.Float("health", 1f, 500f, "Leben zu Beginn");
            SpeedPxPerSecond = r.Float("speedPxPerSecond", 100f, 400f, "Lauftempo");
            Guns = r.KeyList("guns", ContentKinds.Weapons, 1, 3, "Schusswaffen zu Beginn; die erste ist in der Hand");
            Melee = r.Key("melee", ContentKinds.Weapons, "Nahkampfwaffe zu Beginn");
            Items = r.KeyList("items", ContentKinds.Items, 0, 6, "Items zu Beginn");
            Characters = new PerBrother(r.Object("characters", "Figurensätze"), ContentKinds.Characters, "Figurensatz");
            Portraits = new PerBrother(r.Object("portraits", "Porträts"), ContentKinds.Sprites, "Porträt");
            AbilityName = r.Text("abilityName", "Name der Fähigkeit");
            AbilityDescription = reader.Describe("abilityDescription", "Beschreibung der Fähigkeit mit Platzhaltern");
            AbilityHint = reader.Describe("abilityHint", "Kurzhinweis im Spiel mit Platzhaltern");
            PassiveDescription = reader.Describe("passiveDescription", "Beschreibung der Dauerwirkungen mit Platzhaltern");
            AbilityCooldownSeconds = r.Float("abilityCooldownSeconds", 0.5f, 60f, "Wartezeit der Fähigkeit; läuft nur bei Wirkung");
            AbilitySound = r.Key("abilitySound", ContentKinds.Sounds, "Klang der Fähigkeit");
            Ability = reader.Block("ability", BlockFamily.Ability, "Fähigkeit");
            Passives = reader.Blocks("passives", BlockFamily.Passive, 8, "Dauerwirkungen");
        }

        public string Name { get; }
        public bool IsHidden { get; }
        public int Order { get; }
        public float Health { get; }
        public float SpeedPxPerSecond { get; }
        public IReadOnlyList<string> Guns { get; }
        public string Melee { get; }
        public IReadOnlyList<string> Items { get; }
        public PerBrother Characters { get; }
        public PerBrother Portraits { get; }
        public string AbilityName { get; }
        public string AbilityDescription { get; }
        public string AbilityHint { get; }
        public string PassiveDescription { get; }
        public float AbilityCooldownSeconds { get; }
        public string AbilitySound { get; }
        public BlockSpec Ability { get; }
        public IReadOnlyList<BlockSpec> Passives { get; }
    }
}
