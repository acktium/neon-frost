using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>Beschreibt ein Ding in der Welt: Körper, Deckung, Leben, Licht und was man damit tun kann.</summary>
    public sealed class PropDef : Def
    {
        public PropDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Spiel");
            Sprites = r.KeyList("sprites", ContentKinds.Sprites, 1, 12, "Bilder je Variante; die Variante im Level zählt ab 0");
            BlocksMovement = r.Bool("blocksMovement", "versperrt den Weg");
            BlocksBullets = r.Bool("blocksBullets", "hält Kugeln auf");
            BlocksSight = r.Bool("blocksSight", "versperrt die Sicht");
            Cover = r.Enum<CoverKind>("cover", "Deckung");
            FootprintTilesX = r.Int("footprintTilesX", 1, 6, "belegte Kacheln in der Breite");
            FootprintTilesY = r.Int("footprintTilesY", 1, 6, "belegte Kacheln in der Tiefe");
            IsDestructible = r.Bool("destructible", "kann kaputtgehen");
            Health = IsDestructible ? r.Float("health", 1f, 2000f, "Haltbarkeit") : 0f;
            Body = r.ObjectOrNull("body", "Körper relativ zum Fußpunkt; fehlt, wenn man hindurchgeht") is FieldReader body
                ? new PropBodyDef(body)
                : null;
            Explosion = r.ObjectOrNull("explosion", "Explosion bei Zerstörung") is FieldReader explosion
                ? new PropExplosionDef(explosion)
                : null;
            Light = r.ObjectOrNull("light", "Lichtquelle") is FieldReader light ? new PropLightDef(light) : null;
            Interaction = r.ObjectOrNull("interaction", "was Interagieren bewirkt") is FieldReader interaction
                ? new PropInteractionDef(interaction)
                : null;
            Turret = r.ObjectOrNull("turret", "Werte eines Geschützes") is FieldReader turret ? new TurretDef(turret) : null;
            Camera = r.ObjectOrNull("camera", "Werte einer Kamera") is FieldReader camera ? new SecurityCameraDef(camera) : null;
            Loot = ReadLoot(r);
            BreakSound = r.KeyOr("breakSound", ContentKinds.Sounds, "", "Klang beim Zerbrechen; fehlt er, gilt der aus tuning/audio.json");
            BreakSoundFactor = r.FloatOr("breakSoundFactor", 0f, 2f, 1f, "Faktor auf dessen Lautstärke; 0 heißt still");
            if ((BlocksMovement || BlocksBullets) && Body == null && r.Has("blocksMovement"))
            {
                r.ReportRule("blocksMovement", "Prop ohne Körper soll etwas aufhalten", "body fehlt", "ein Körper",
                    "Kugeln und Figuren gingen hindurch.", "Ergänze body oder setze blocksMovement und blocksBullets auf false.");
            }
        }

        public string Name { get; }
        public IReadOnlyList<string> Sprites { get; }
        public bool BlocksMovement { get; }
        public bool BlocksBullets { get; }
        public bool BlocksSight { get; }
        public CoverKind Cover { get; }
        public int FootprintTilesX { get; }
        public int FootprintTilesY { get; }
        public bool IsDestructible { get; }

        /// <summary>0, wenn das Prop unzerstörbar ist.</summary>
        public float Health { get; }

        // Alles Folgende ist null, wenn das Prop es nicht hat.
        public PropBodyDef Body { get; }
        public PropExplosionDef Explosion { get; }
        public PropLightDef Light { get; }
        public PropInteractionDef Interaction { get; }
        public TurretDef Turret { get; }
        public SecurityCameraDef Camera { get; }

        public IReadOnlyList<PropLootDef> Loot { get; }

        /// <summary>Leer: Es gilt der allgemeine Klang; ein Prop mit Explosion klingt nur nach ihr.</summary>
        public string BreakSound { get; }

        public float BreakSoundFactor { get; }

        private static IReadOnlyList<PropLootDef> ReadLoot(FieldReader r)
        {
            var loot = new List<PropLootDef>();
            foreach (FieldReader entry in r.ObjectListOrEmpty("lootOnDestroy", 6, "Beute bei Zerstörung; jeder Eintrag würfelt für sich"))
            {
                loot.Add(new PropLootDef(entry));
            }

            return loot;
        }
    }
}
