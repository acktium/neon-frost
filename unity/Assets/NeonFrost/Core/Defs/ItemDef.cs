using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Beschreibt ein Item, das ein Bruder einsteckt und mit einem Tastendruck benutzt.</summary>
    public sealed class ItemDef : Def
    {
        public ItemDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Spiel");
            Description = reader.Describe("description", "Beschreibung mit Platzhaltern");
            Icon = r.Key("icon", ContentKinds.Sprites, "Bild");
            ShopPriceCredits = r.Int("shopPriceCredits", 1, 1000, "Grundpreis im Laden in Credits");
            LootWeight = r.Int("lootWeight", 0, 10, "Gewicht in zufälliger Beute; 0 heißt nie");
            VendingWeight = r.Int("vendingWeight", 0, 10, "Gewicht im Automaten; 0 heißt nie");
            Sound = r.Key("sound", ContentKinds.Sounds, "Klang beim Benutzen");
            Use = reader.Block("use", BlockFamily.ItemUse, "Wirkung beim Benutzen");
        }

        public string Name { get; }
        public string Description { get; }
        public string Icon { get; }
        public int ShopPriceCredits { get; }
        public int LootWeight { get; }
        public int VendingWeight { get; }
        public string Sound { get; }
        public BlockSpec Use { get; }
    }
}
