using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>Nennt die Viertel der Stadt von unten nach oben.</summary>
    public enum District
    {
        Undercity,
        NeonBazaar,
        FrostHarbor,
        Corporate,
        NorthTower
    }

    /// <summary>Nennt die Jahreszeiten.</summary>
    public enum Season
    {
        Winter,
        Spring,
        Summer,
        Autumn
    }

    /// <summary>Beschreibt eine Ebene: Viertel, Bewohner, Aufträge, Level-Varianten, Musik und Licht.</summary>
    public sealed class FloorDef : Def
    {
        private const int AmbientParts = 3;
        private const int MaxStages = 9;
        private const int LaneColorCount = 2;

        /// <summary>Kennungen der Viertel in allen Dateien, in der Reihenfolge von District.</summary>
        public static readonly IReadOnlyList<string> DistrictKeys = new[]
        {
            "undercity", "neon_bazaar", "frost_harbor", "corporate", "north_tower"
        };

        public FloorDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Number = r.Int("number", 1, 99, "Nummer der Ebene, wie im Dateinamen");
            Name = r.Text("name", "Name der Ebene");
            DistrictName = r.Text("districtName", "Name des Viertels im Spiel");
            District = ReadDistrict(r);
            Season = r.EnumOr("season", Season.Winter, "Jahreszeit dieser Ebene auf der Reise durchs Jahr");
            Boss = r.KeyOr("boss", ContentKinds.Bosses, "", "Boss dieser Ebene");
            Track = r.Key("track", ContentKinds.Music, "Musikstück");
            Stages = ReadStages(r);
            Levels = Stages.Count > 0 ? LevelsOf(Stages)
                : r.KeyList("levels", ContentKinds.Levels, 1, 20, "Level-Varianten; je Lauf wird eine gewählt. Entfällt mit stages");
            Objectives = r.KeyList("objectives", ContentKinds.Objectives, 1, 10, "Auftragsarten, die hier vorkommen");
            EnemyMix = r.IntMap("enemyMix", ContentKinds.Enemies, 1, 1000,
                "Bewohner und Gegner mit ihrer Häufigkeit über alle Varianten");
            AmbientLight = r.FloatList("ambientLight", 0f, 2f, AmbientParts, AmbientParts, "Umgebungslicht als Anteil Rot, Grün, Blau");
            AccentColor = r.Color("accentColor", "Leitfarbe des Viertels");
            BulbColors = r.ColorList("bulbColors", 1, 10, "Farben der Lichterketten");
            WindowColor = r.Color("windowColor", "Farbe erleuchteter Fenster");
            LaneColors = r.ColorList("laneColors", LaneColorCount, LaneColorCount,
                "Farben der Neonbahnen um die Häuser, abwechselnd; die zweite trägt auch der Hauptweg");
            LandmarkColor = r.Color("landmarkColor", "Farbe des Bodenbilds am Wahrzeichen");
        }

        public int Number { get; }
        public string Name { get; }
        public string DistrictName { get; }
        public District District { get; }

        /// <summary>Gilt nur auf der Reise durchs Jahr; was wirklich herrscht, steht in FloorState.Season.</summary>
        public Season Season { get; }

        /// <summary>Leer, wenn die Ebene keinen Boss hat.</summary>
        public string Boss { get; }

        public string Track { get; }

        /// <summary>Etagen von unten nach oben; leer, wenn die Ebene nur aus einer Karte besteht.</summary>
        public IReadOnlyList<StageDef> Stages { get; }

        /// <summary>Alle Karten der Ebene, auch die aller Etagen.</summary>
        public IReadOnlyList<string> Levels { get; }

        public IReadOnlyList<string> Objectives { get; }
        public IReadOnlyDictionary<string, int> EnemyMix { get; }
        public IReadOnlyList<float> AmbientLight { get; }
        public ColorRgb AccentColor { get; }
        public IReadOnlyList<ColorRgb> BulbColors { get; }
        public ColorRgb WindowColor { get; }
        public IReadOnlyList<ColorRgb> LaneColors { get; }
        public ColorRgb LandmarkColor { get; }

        /// <summary>Nummer der obersten Etage; 1 ohne Etagen.</summary>
        public int LastStage => System.Math.Max(1, Stages.Count);

        /// <summary>Karten, die auf dieser Etage in Frage kommen.</summary>
        /// <param name="stage">Etage ab 1.</param>
        public IReadOnlyList<string> LevelsOn(int stage)
        {
            return Stages.Count > 0 ? Stages[stage - 1].Levels : Levels;
        }

        /// <summary>Boss auf dieser Etage; leer unterhalb der obersten.</summary>
        public string BossOn(int stage)
        {
            return stage >= LastStage ? Boss : "";
        }

        /// <summary>Etage, zu der diese Karte gehört; 1, wenn die Ebene keine Etagen hat oder die Karte nicht kennt.</summary>
        public int StageOf(string level)
        {
            for (int i = 0; i < Stages.Count; i++)
            {
                foreach (string candidate in Stages[i].Levels)
                {
                    if (candidate == level)
                    {
                        return i + 1;
                    }
                }
            }

            return 1;
        }

        private static IReadOnlyList<StageDef> ReadStages(FieldReader r)
        {
            var stages = new List<StageDef>();
            foreach (FieldReader entry in r.ObjectListOrEmpty("stages", MaxStages,
                "Etagen von unten nach oben, statt levels; der Boss wartet nur auf der letzten"))
            {
                stages.Add(new StageDef(entry));
            }

            return stages;
        }

        private static IReadOnlyList<string> LevelsOf(IReadOnlyList<StageDef> stages)
        {
            var levels = new List<string>();
            foreach (StageDef stage in stages)
            {
                levels.AddRange(stage.Levels);
            }

            return levels;
        }

        private static District ReadDistrict(FieldReader r)
        {
            string key = r.Text("district", "Viertel: " + string.Join(", ", DistrictKeys));
            for (int i = 0; i < DistrictKeys.Count; i++)
            {
                if (DistrictKeys[i] == key)
                {
                    return (District)i;
                }
            }

            r.ReportRule("district", "Viertel gibt es nicht", "\"" + key + "\"", string.Join(", ", DistrictKeys),
                "Die Ebene hätte weder Preise noch Bilder ihres Viertels.", "Nimm eine der erlaubten Kennungen.");
            return District.Undercity;
        }
    }
}
