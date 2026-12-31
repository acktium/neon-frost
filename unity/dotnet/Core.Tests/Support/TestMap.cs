using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Support
{
    /// <summary>
    /// Macht aus einer kleinen Zeichenkarte eine echte LevelDef, auf demselben Leseweg wie eine Leveldatei. Zeichen:
    /// # Wand, X Stahlwand, W Fenster, D Tür, L verriegelte Tür, ~ Eis, . Boden; A Kai, B Milo, 1 bis 9 gemerkte Orte;
    /// n Nahkämpfer, s Schütze, u Unbeteiligter; o Fass, c Kiste, h Spind (hohe Deckung); E Aufzug.
    /// Zu kleine Karten werden mit Wand aufgefüllt.
    /// </summary>
    internal sealed class TestMap
    {
        private const int MinTiles = 10;
        private const int TilePx = 48;

        private static readonly IReadOnlyDictionary<char, string> Actors = new Dictionary<char, string>
        {
            { 'n', TestContent.Brawler }, { 's', TestContent.Shooter }, { 'u', TestContent.Dummy }
        };

        private static readonly IReadOnlyDictionary<char, string> Props = new Dictionary<char, string>
        {
            { 'o', "barrel" }, { 'c', "crate" }, { 'h', "locker" }, { 'E', "elevator" }
        };

        private readonly Dictionary<char, Vec2> spots = new Dictionary<char, Vec2>();
        private readonly List<string> spawns = new List<string>();
        private readonly List<string> props = new List<string>();
        private readonly List<string> doors = new List<string>();
        private readonly List<string> rows = new List<string>();

        /// <summary>Wetterangabe einer Karte ganz im Freien.</summary>
        public const string OpenSky = "{ \"outdoor\": true, \"roofedTileRects\": [] }";

        /// <summary>Wetterangabe der Karte; ohne eigene liegt sie ganz unter einem Dach.</summary>
        public string Weather { get; set; } = "{ \"outdoor\": false, \"roofedTileRects\": [] }";

        public TestMap(params string[] map)
        {
            int width = System.Math.Max(MinTiles, map.Max(row => row.Length));
            int height = System.Math.Max(MinTiles, map.Length);
            for (int y = 0; y < height; y++)
            {
                string row = (y < map.Length ? map[y] : "").PadRight(width, '#');
                rows.Add(new string(row.Select((sign, x) => Read(sign, x, y)).ToArray()));
            }

            if (!spots.ContainsKey('E'))
            {
                // Der Aufzug ist Pflicht; ohne Zeichen steckt er unerreichbar in der Eckwand.
                Read('E', width - 1, height - 1);
            }
        }

        /// <summary>Unter freiem Himmel: Streifen, Vorfälle und Blitze sind möglich.</summary>
        public bool IsOutdoor
        {
            set => Weather = value ? OpenSky : Weather;
        }

        /// <summary>Sperrbereich des Konzerns als "Spalte, Zeile, Breite, Höhe" in Kacheln; null ohne.</summary>
        public string RestrictedTiles { get; set; }

        /// <summary>Mitte der Kachel mit diesem Zeichen, in Weltpixeln.</summary>
        public Vec2 Spot(char sign)
        {
            return spots[sign];
        }

        public bool Has(char sign)
        {
            return spots.ContainsKey(sign);
        }

        public LevelDef ToLevel()
        {
            var context = new ContentReadContext();
            FieldReader fields = ContentFile.Open(new MemoryContentSource().With("test.json", ToJson()), "test.json", "Testkarte", context);
            var level = new LevelDef(new DefReader(fields, "test", null, new Dictionary<string, object>()));
            fields.Finish();
            Assert.That(context.Problems.Format(), Is.Empty);
            return level;
        }

        private static string Point(Vec2 pos)
        {
            return "\"xPx\": " + pos.X.ToString(CultureInfo.InvariantCulture)
                + ", \"yPx\": " + pos.Y.ToString(CultureInfo.InvariantCulture);
        }

        private char Read(char sign, int x, int y)
        {
            var center = new Vec2((x + 0.5f) * TilePx, (y + 0.5f) * TilePx);
            if ("#XW~.".IndexOf(sign) >= 0)
            {
                return sign;
            }

            if (sign == 'D' || sign == 'L')
            {
                doors.Add("{ \"id\": \"d" + (doors.Count + 1) + "\", \"tileX\": " + x + ", \"tileY\": " + y
                    + ", \"wall\": \"vertical\", \"locked\": " + (sign == 'L' ? "true, \"leadsTo\": \"restricted\"" : "false")
                    + ", \"rooms\": [] }");
                return sign;
            }

            spots[sign] = center;
            if (Actors.TryGetValue(sign, out string actor))
            {
                string faction = actor == TestContent.Dummy ? "civil" : "psycho";
                spawns.Add("{ \"id\": \"n" + (spawns.Count + 1) + "\", \"kind\": \"" + actor + "\", " + Point(center)
                    + ", \"faction\": \"" + faction + "\", \"behavior\": \"idle\" }");
            }
            else if (Props.TryGetValue(sign, out string prop))
            {
                props.Add("{ \"id\": \"p" + (props.Count + 1) + "\", \"kind\": \"" + prop + "\", " + Point(center)
                    + ", \"rotationDeg\": 0, \"variant\": 0" + (sign == 'E' ? ", \"tag\": \"exit\"" : "") + " }");
            }
            else if (sign != 'A' && sign != 'B' && !char.IsDigit(sign))
            {
                throw new ArgumentException("Unbekanntes Zeichen in der Testkarte: " + sign);
            }

            return '.';
        }

        private string RoomJson()
        {
            return RestrictedTiles == null ? "" : "{ \"id\": 0, \"kind\": \"office\", \"tileRect\": [" + RestrictedTiles
                + "], \"owner\": \"corp\", \"restricted\": true }";
        }

        private Vec2 StartOf(char sign)
        {
            return spots.TryGetValue(sign, out Vec2 pos) ? pos : spots.TryGetValue(sign == 'A' ? 'B' : 'A', out pos) ? pos : Vec2.Zero;
        }

        private string ToJson()
        {
            Vec2 elevator = spots['E'];
            string elevatorProp = "p" + (props.FindIndex(prop => prop.Contains("\"exit\"")) + 1);
            string point = "[" + (TilePx * 2) + ", " + (TilePx * 2) + "]";
            return "{ \"formatVersion\": 1, \"floor\": 1, \"name\": \"Test\", \"district\": 1, \"theme\": \"test\", \"seed\": 1,"
                + " \"checked\": true, \"check\": { \"startPoints\": 2, \"objectiveTargets\": 0, \"stations\": 0, \"rooms\": 0,"
                + " \"pickups\": 0, \"spawns\": 0, \"elevator\": true, \"keycardWithoutLockedDoor\": true, \"roomShareReachable\": 1,"
                + " \"checkRadiusPx\": 12, \"gridPx\": 4, \"reachPx\": 40 }, \"repairs\": [], \"movedSpawns\": 0, \"droppedSpawns\": 0,"
                + " \"widthTiles\": " + rows[0].Length + ", \"heightTiles\": " + rows.Count + ", \"tileSizePx\": " + TilePx + ","
                + " \"surroundings\": \"roof\", \"weather\": " + Weather + ","
                + " \"startPoints\": [ { \"player\": \"big\", " + Point(StartOf('A')) + " }, { \"player\": \"small\", "
                + Point(StartOf('B')) + " } ],"
                + " \"elevator\": { " + Point(elevator) + ", \"tileRect\": [" + (int)(elevator.X / TilePx) + ", "
                + (int)(elevator.Y / TilePx) + ", 1, 1], \"prop\": \"" + elevatorProp + "\" },"
                + " \"landmarks\": { \"mainPx\": " + point + ", \"quietPx\": " + point + ", \"discoveryPx\": " + point + " },"
                + " \"legend\": { \"#\": \"wall\", \"X\": \"wall_steel\", \"W\": \"window\", \"D\": \"door\", \"L\": \"door_locked\","
                + " \"~\": \"ice\", \".\": \"floor_factory\" }, \"tiles\": [\"" + string.Join("\", \"", rows) + "\"],"
                + " \"objectives\": [], \"rooms\": [" + RoomJson() + "], \"buildings\": [], \"cutCorners\": [], \"zones\": [],"
                + " \"doors\": [" + string.Join(", ", doors) + "], \"stations\": [], \"security\": [],"
                + " \"spawns\": [" + string.Join(", ", spawns) + "], \"pickups\": [],"
                + " \"props\": [" + string.Join(", ", props) + "], \"lights\": [] }";
        }
    }
}
