using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Beschreibt ein Cyber-Implantat, das ein Bruder den ganzen Lauf behält.</summary>
    public sealed class ModDef : Def
    {
        public ModDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Spiel");
            Description = reader.Describe("description", "Beschreibung mit Platzhaltern");
            Color = r.Color("color", "Farbe von Rahmen und Meldung");
            Icon = r.Key("icon", ContentKinds.Sprites, "Bild");
            Passives = reader.Blocks("passives", BlockFamily.Passive, 4, "Dauerwirkungen");
        }

        public string Name { get; }
        public string Description { get; }
        public ColorRgb Color { get; }
        public string Icon { get; }
        public IReadOnlyList<BlockSpec> Passives { get; }
    }

    /// <summary>Beschreibt ein Elite-Implantat, das ein Gegner sichtbar trägt.</summary>
    public sealed class AffixDef : Def
    {
        public AffixDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name über dem Kopf");
            Description = reader.Describe("description", "Beschreibung mit Platzhaltern");
            Color = r.Color("color", "Farbe der Anzeige");
            Passives = reader.Blocks("passives", BlockFamily.Passive, 4, "Dauerwirkungen");
        }

        public string Name { get; }
        public string Description { get; }
        public ColorRgb Color { get; }
        public IReadOnlyList<BlockSpec> Passives { get; }
    }
}
