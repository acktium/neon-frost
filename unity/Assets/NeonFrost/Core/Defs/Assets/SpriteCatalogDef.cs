using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Assets
{
    /// <summary>Beschreibt ein Bild: Größe, Ankerpunkt und ob es eine Leuchtebene hat.</summary>
    public sealed class SpriteDef
    {
        internal SpriteDef(FieldReader r)
        {
            Id = r.Text("id", "Pfad ohne Endung, zugleich die Kennung");
            Width = r.Int("width", 1, 4096, "Breite des Bildes in Bildpunkten");
            Height = r.Int("height", 1, 4096, "Höhe des Bildes in Bildpunkten");
            AnchorX = r.Float("anchorX", -4096f, 4096f, "Ankerpunkt von links in Bildpunkten");
            AnchorY = r.Float("anchorY", -4096f, 4096f, "Ankerpunkt von oben in Bildpunkten");
            HasGlow = r.Bool("glow", "es gibt dazu ein Bild <id>_glow");
            IsAdditive = r.BoolOr("additive", false, "wird als Licht addiert");
        }

        public string Id { get; }
        public int Width { get; }
        public int Height { get; }
        public float AnchorX { get; }
        public float AnchorY { get; }
        public bool HasGlow { get; }
        public bool IsAdditive { get; }
    }

    /// <summary>Beschreibt einen Figurensatz: Richtungen, Laufbilder und Ansatzpunkte.</summary>
    public sealed class CharacterSpriteDef
    {
        internal CharacterSpriteDef(string id, FieldReader r)
        {
            Id = id;
            Directions = r.TextList("directions", 1, 8, "Blickrichtungen im Dateinamen");
            IdleFrames = r.Int("idleFrames", 1, 16, "Bilder im Stand");
            WalkFrames = r.Int("walkFrames", 1, 16, "Bilder beim Laufen");
            LeftMirrorsRight = r.Bool("leftMirrorsRight", "links ist das gespiegelte rechte Bild");
            HeadX = r.Float("headX", 0f, 500f, "Kopfmitte von links in Bildpunkten");
            HeadY = r.Float("headY", 0f, 500f, "Kopfmitte von oben in Bildpunkten");
            HandX = r.Float("handX", 0f, 500f, "Hand von links in Bildpunkten");
            HandY = r.Float("handY", 0f, 500f, "Hand von oben in Bildpunkten");
            Corpse = r.Key("corpse", ContentKinds.Sprites, "Bild am Boden");
            IsFlying = r.Bool("flying", "schwebt");
        }

        public string Id { get; }
        public IReadOnlyList<string> Directions { get; }
        public int IdleFrames { get; }
        public int WalkFrames { get; }
        public bool LeftMirrorsRight { get; }
        public float HeadX { get; }
        public float HeadY { get; }
        public float HandX { get; }
        public float HandY { get; }
        public string Corpse { get; }
        public bool IsFlying { get; }
    }

    /// <summary>Beschreibt eine Bildvariante eines Props.</summary>
    public sealed class PropSpriteDef
    {
        internal PropSpriteDef(string id, FieldReader r)
        {
            Id = id;
            r.Context.References.Add(new KeyReference(ContentKinds.Sprites, id, r.File, r.Line, "props"));
            Kind = r.Key("kind", ContentKinds.Props, "Art des Props");
            Variant = r.Int("variant", 0, 50, "Nummer der Variante");
            VariantCount = r.Int("variants", 1, 50, "Zahl der Varianten");
            IsFlat = r.Bool("flat", "liegt flach und verdeckt nichts");
            Destroyed = r.KeyOrNull("destroyed", ContentKinds.Sprites, "Bild nach der Zerstörung");
            District = r.TextOr("district", "", "nur in diesem Viertel");
            GlowStrength = r.FloatOr("glowStrength", 0f, 1f, 1f, "Stärke der Leuchtebene; Schrift wird bei voller Stärke unlesbar");
        }

        public string Id { get; }
        public string Kind { get; }
        public int Variant { get; }
        public int VariantCount { get; }
        public bool IsFlat { get; }

        /// <summary>null, wenn es kein eigenes Bild gibt.</summary>
        public string Destroyed { get; }

        public string District { get; }
        public float GlowStrength { get; }
    }

    /// <summary>Hält die Maße der Kachelbilder.</summary>
    public sealed class TileSpriteDef
    {
        internal TileSpriteDef(FieldReader r)
        {
            PixelsPerTile = r.Int("pixelsPerTile", 8, 256, "Bildpunkte je Kachel");
            WallHeightPx = r.Int("wallHeightPx", 0, 256, "sichtbare Wandhöhe");
            WallTopOffsetY = r.Int("wallTopOffsetY", -256, 256, "Versatz der Wandkrone nach unten");
            WallFaceOffsetY = r.Int("wallFaceOffsetY", -256, 256, "Versatz der Wandfläche nach unten");
            FieldReader bits = r.Object("wallTopBits", "Wertigkeit der Nachbarn in der Nummer der Wandkrone");
            NorthBit = bits.Int("north", 1, 8, "Nachbar im Norden");
            EastBit = bits.Int("east", 1, 8, "Nachbar im Osten");
            SouthBit = bits.Int("south", 1, 8, "Nachbar im Süden");
            WestBit = bits.Int("west", 1, 8, "Nachbar im Westen");
            Districts = r.TextList("districts", 1, 20, "Kachelsätze in der Reihenfolge der Viertel");
        }

        public int PixelsPerTile { get; }
        public int WallHeightPx { get; }
        public int WallTopOffsetY { get; }
        public int WallFaceOffsetY { get; }
        public int NorthBit { get; }
        public int EastBit { get; }
        public int SouthBit { get; }
        public int WestBit { get; }
        public IReadOnlyList<string> Districts { get; }
    }

    /// <summary>Hält alle Angaben aus sprites/sprites.json.</summary>
    public sealed class SpriteCatalogDef
    {
        private readonly Dictionary<string, SpriteDef> byId = new Dictionary<string, SpriteDef>(StringComparer.Ordinal);

        internal SpriteCatalogDef(FieldReader r)
        {
            Tiles = new TileSpriteDef(r.Object("tiles", "Maße der Kachelbilder"));
            var characters = new List<CharacterSpriteDef>();
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("characters", 1, 1000, "Figurensätze"))
            {
                characters.Add(new CharacterSpriteDef(entry.Key, entry.Value));
            }

            var props = new List<PropSpriteDef>();
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("props", 1, 1000, "Bildvarianten der Props"))
            {
                props.Add(new PropSpriteDef(entry.Key, entry.Value));
            }

            var sprites = new List<SpriteDef>();
            foreach (FieldReader entry in r.ObjectList("sprites", 1, 20000, "alle Bilder"))
            {
                var sprite = new SpriteDef(entry);
                if (byId.TryAdd(sprite.Id, sprite))
                {
                    sprites.Add(sprite);
                }
                else
                {
                    entry.ReportRule("id", "Bild steht doppelt", "\"" + sprite.Id + "\"", "jede Kennung einmal",
                        ProblemFactory.DefaultConsequence, "Lösche einen der beiden Einträge.");
                }
            }

            Characters = characters;
            Props = props;
            Sprites = sprites;
        }

        public TileSpriteDef Tiles { get; }
        public IReadOnlyList<CharacterSpriteDef> Characters { get; }
        public IReadOnlyList<PropSpriteDef> Props { get; }
        public IReadOnlyList<SpriteDef> Sprites { get; }

        public bool Contains(string id)
        {
            return byId.ContainsKey(id);
        }

        public SpriteDef this[string id] => byId.TryGetValue(id, out SpriteDef sprite)
            ? sprite
            : throw new KeyNotFoundException("Bild \"" + id + "\" steht nicht in sprites.json.");
    }
}
