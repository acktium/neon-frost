using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Defs.Levels
{
    /// <summary>Beschreibt eine geprüfte Karte: Kacheln, Räume, Figuren, Props und Aufträge (docs/levelformat.md).</summary>
    public sealed class LevelDef : Def
    {
        private const int FormatVersion = 1;
        private const int MaxThings = 5000;

        public LevelDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            r.Int("formatVersion", FormatVersion, FormatVersion, "Fassung des Levelformats");
            Floor = r.Int("floor", 1, 99, "Ebene");
            Stage = r.TextOr("stage", "", "Kennung der Turm-Etage; fehlt bei einer ganzen Ebene und an der Spitze des Turms");
            Name = r.Text("name", "Anzeigename");
            DistrictNumber = r.Int("district", 1, 5, "Viertel, gezählt ab 1");
            Theme = r.Text("theme", "Kennung des Viertels: undercity, neon_bazaar, frost_harbor, corporate oder north_tower");
            WidthTiles = r.Int("widthTiles", 10, LevelFields.MaxTile, "Breite in Kacheln");
            HeightTiles = r.Int("heightTiles", 10, LevelFields.MaxTile, "Höhe in Kacheln");
            TileSizePx = r.Int("tileSizePx", 8, 256, "Kantenlänge einer Kachel");
            Surroundings = r.Enum<Surroundings>("surroundings", "was jenseits der Karte zu sehen ist");
            FieldReader weather = r.Object("weather", "Wetter auf dieser Ebene");
            IsOutdoor = weather.Bool("outdoor", "false: Die ganze Ebene ist überdacht");
            RoofedTiles = LevelFields.Rects(weather, "roofedTileRects", 0, "überdachte Bereiche");
            TileKinds = ReadTiles(r);
            ReadStartPoints(r, out Vec2 bigStart, out Vec2 smallStart);
            BigStart = bigStart;
            SmallStart = smallStart;
            Elevator = new LevelElevator(r.Object("elevator", "Abfahrt"));
            FieldReader landmarks = r.Object("landmarks", "besondere Orte");
            MainLandmark = LevelFields.Point(landmarks, "mainPx", "Wahrzeichen [x, y]");
            QuietPlace = LevelFields.Point(landmarks, "quietPx", "Ruheort [x, y]");
            Discovery = LevelFields.Point(landmarks, "discoveryPx", "Entdeckungsort [x, y]");
            Objectives = Read(r, "objectives", "Aufträge", o => new LevelObjective(o));
            Rooms = Read(r, "rooms", "Räume", o => new LevelRoom(o));
            Buildings = Read(r, "buildings", "Häuser", o => new LevelBuilding(o));
            CutCorners = Read(r, "cutCorners", "abgeschrägte Hausecken", o => new LevelCutCorner(o));
            Zones = Read(r, "zones", "Gebiete", o => new LevelZone(o));
            Doors = Read(r, "doors", "Türen", o => new LevelDoor(o));
            Stations = Read(r, "stations", "Orte zum Ansprechen und Benutzen", o => new LevelStation(o));
            Security = Read(r, "security", "Kameras und Geschütze", o => new LevelSecurity(o));
            Spawns = Read(r, "spawns", "Figuren", o => new LevelSpawn(o));
            Pickups = Read(r, "pickups", "Funde und Waren", o => new LevelPickup(o));
            Props = Read(r, "props", "Props", o => new LevelProp(o));
            Lights = Read(r, "lights", "ruhende Lichter", o => new LevelLight(o));
            ReadOrigin(r);
        }

        public int Floor { get; }

        /// <summary>Kennung der Turm-Etage oder leer, wenn die Karte eine ganze Ebene ist.</summary>
        public string Stage { get; }

        /// <summary>Etage des Turms: kleiner als eine Ebene, ohne Boss, mit einem einzigen Auftrag und einem Balkon.</summary>
        public bool IsStage => Stage.Length > 0;

        public string Name { get; }
        public int DistrictNumber { get; }
        public string Theme { get; }
        public int WidthTiles { get; }
        public int HeightTiles { get; }
        public int TileSizePx { get; }
        public Surroundings Surroundings { get; }
        public bool IsOutdoor { get; }
        public IReadOnlyList<TileRect> RoofedTiles { get; }

        /// <summary>Kachelart je Kachel, zeilenweise: Stelle y * WidthTiles + x.</summary>
        public IReadOnlyList<string> TileKinds { get; }

        public Vec2 BigStart { get; }
        public Vec2 SmallStart { get; }
        public LevelElevator Elevator { get; }
        public Vec2 MainLandmark { get; }
        public Vec2 QuietPlace { get; }
        public Vec2 Discovery { get; }
        public IReadOnlyList<LevelObjective> Objectives { get; }
        public IReadOnlyList<LevelRoom> Rooms { get; }
        public IReadOnlyList<LevelBuilding> Buildings { get; }
        public IReadOnlyList<LevelCutCorner> CutCorners { get; }
        public IReadOnlyList<LevelZone> Zones { get; }
        public IReadOnlyList<LevelDoor> Doors { get; }
        public IReadOnlyList<LevelStation> Stations { get; }
        public IReadOnlyList<LevelSecurity> Security { get; }
        public IReadOnlyList<LevelSpawn> Spawns { get; }
        public IReadOnlyList<LevelPickup> Pickups { get; }
        public IReadOnlyList<LevelProp> Props { get; }
        public IReadOnlyList<LevelLight> Lights { get; }

        private static IReadOnlyList<T> Read<T>(FieldReader r, string name, string description, Func<FieldReader, T> create)
        {
            var result = new List<T>();
            foreach (FieldReader entry in r.ObjectList(name, 0, MaxThings, description))
            {
                result.Add(create(entry));
            }

            return result;
        }

        private IReadOnlyList<string> ReadTiles(FieldReader r)
        {
            var kindByChar = new Dictionary<char, string>();
            foreach (KeyValuePair<string, string> entry in r.TextMap("legend", 1, 50, "Kachelart je Zeichen"))
            {
                r.Context.References.Add(new KeyReference(ContentKinds.Tiles, entry.Value, r.File, r.LineOf("legend"),
                    "legend." + entry.Key));
                kindByChar[entry.Key[0]] = entry.Value;
            }

            IReadOnlyList<string> rows = r.TextList("tiles", 1, LevelFields.MaxTile, "eine Zeile je Kachelreihe");
            var result = new string[WidthTiles * HeightTiles];
            if (rows.Count != HeightTiles)
            {
                ReportTiles(r, rows.Count + " Zeilen", HeightTiles + " Zeilen (heightTiles)");
                return result;
            }

            for (int y = 0; y < rows.Count; y++)
            {
                if (rows[y].Length != WidthTiles)
                {
                    ReportTiles(r, "Zeile " + (y + 1) + " hat " + rows[y].Length + " Zeichen", WidthTiles + " Zeichen (widthTiles)");
                    return result;
                }

                for (int x = 0; x < WidthTiles; x++)
                {
                    if (!kindByChar.TryGetValue(rows[y][x], out result[y * WidthTiles + x]))
                    {
                        ReportTiles(r, "Zeichen \"" + rows[y][x] + "\" in Zeile " + (y + 1), "nur Zeichen aus legend");
                        return result;
                    }
                }
            }

            return result;
        }

        private static void ReportTiles(FieldReader r, string actual, string allowed)
        {
            r.ReportRule("tiles", "Kachelkarte passt nicht", actual, allowed, "Die Karte hätte Löcher.",
                "Gleiche tiles, legend, widthTiles und heightTiles aneinander an.");
        }

        private static void ReadStartPoints(FieldReader r, out Vec2 big, out Vec2 small)
        {
            big = Vec2.Zero;
            small = Vec2.Zero;
            foreach (FieldReader start in r.ObjectList("startPoints", 2, 2, "Startpunkt je Bruder"))
            {
                BrotherSlot slot = start.Enum<BrotherSlot>("player", "big ist Kai, small ist Milo");
                Vec2 position = LevelFields.Position(start);
                if (slot == BrotherSlot.Big)
                {
                    big = position;
                }
                else
                {
                    small = position;
                }
            }
        }

        // Herkunft und Prüfvermerk: Das Spiel braucht sie nicht, aber sie sind Teil des Formats und werden mitgeprüft.
        // Alles hier stammt vom Generator und wirkt nicht im Spiel. Eine von Hand gebaute Karte lässt es weg; ob sie spielbar
        // ist, misst der Kartenprüfer bei jeder Prüfung selbst.
        private static void ReadOrigin(FieldReader r)
        {
            r.IntOr("seed", 0, int.MaxValue, 0, "Startwert des Generators, nur Herkunft");
            if (!r.BoolOr("checked", true, "Karte ist geprüft; false sperrt eine unfertige Karte"))
            {
                r.ReportRule("checked", "ungeprüfte Karte", "false", "true", "Ein Auftragsziel könnte unerreichbar sein.",
                    "Prüfe die Karte (docs/levelformat.md) und setze den Wert dann auf true.");
            }

            FieldReader check = r.ObjectOrNull("check", "was der Generator geprüft hat, nur Herkunft");
            if (check != null)
            {
                ReadGeneratorCheck(check);
            }

            foreach (FieldReader repair in r.ObjectListOrEmpty("repairs", MaxThings, "Möbel, die im Weg standen und entfernt wurden"))
            {
                repair.Text("removed", "Art des Möbels");
                repair.Int("tileX", 0, LevelFields.MaxTile, "Kachel von links");
                repair.Int("tileY", 0, LevelFields.MaxTile, "Kachel von oben");
                repair.Text("blocked", "was dadurch versperrt war");
            }

            r.IntOr("movedSpawns", 0, MaxThings, 0, "Zahl versetzter Figuren");
            r.IntOr("droppedSpawns", 0, MaxThings, 0, "Zahl gestrichener Figuren");
        }

        private static void ReadGeneratorCheck(FieldReader check)
        {
            foreach (string name in new[] { "startPoints", "objectiveTargets", "stations", "rooms", "pickups", "spawns" })
            {
                check.Int(name, 0, MaxThings, "Zahl der geprüften Einträge");
            }

            check.Bool("elevator", "Aufzug ist erreichbar");
            check.Bool("keycardWithoutLockedDoor", "eine Schlüsselkarte ist ohne verriegelte Tür erreichbar");
            check.Float("roomShareReachable", 0f, 1f, "erreichbarer Anteil jedes Raums");
            check.Float("checkRadiusPx", 1f, 100f, "Radius des Prüfkreises");
            check.Float("gridPx", 1f, 48f, "Raster der Prüfung");
            check.Float("reachPx", 1f, 200f, "so nah muss man herankommen");
        }
    }
}
