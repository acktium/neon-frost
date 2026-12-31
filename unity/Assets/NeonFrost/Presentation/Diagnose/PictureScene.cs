using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Diagnose
{
    /// <summary>
    /// Beschreibt eine Szene des Bildtests. Eine neue ist ein Eintrag in All; Zeiten zählen in Bildern, 60 sind eine Sekunde.
    /// </summary>
    public sealed class PictureScene
    {
        /// <summary>Die Bilddatei Name.png entsteht nach Frames Bildern.</summary>
        public string Name;
        public int Frames;

        /// <summary>Karte; leer heißt: Es beginnt mit dem Titelmenü.</summary>
        public string Level = "";

        /// <summary>Was an den Inhalten anders ist: Startpunkte, Wetter, Aufträge.</summary>
        public ContentEdit[] Edits = Array.Empty<ContentEdit>();

        /// <summary>Wahr: Vorher schafft der Bot Ebene 1, und der Titel bietet "Fortsetzen" an.</summary>
        public bool NeedsRest;

        /// <summary>Wahr: misst dabei die Zeit je Bild.</summary>
        public bool IsMeasured;

        /// <summary>Option "Geteiltes Bild": dyn oder split.</summary>
        public string ScreenMode = "dyn";

        /// <summary>Füllt die Eingabe eines Bildes; die Zahl zählt ab 0.</summary>
        public Action<GameApp, RawInput, int> Drive = (app, raw, frame) => { };

        public static List<PictureScene> All()
        {
            Action<GameApp, RawInput, int> fight = (app, raw, frame) => PicturePilot.Fight(app, raw);
            return new List<PictureScene>
            {
                new PictureScene { Name = "titel", Frames = 90 },
                new PictureScene
                {
                    Name = "heldenwahl", Frames = 130, Drive = Keys((40, GameKey.Enter), (70, GameKey.Enter), (90, GameKey.None))
                },
                new PictureScene { Name = "optionen", Frames = 100, Drive = Keys((40, GameKey.Down), (60, GameKey.Enter)) },
                new PictureScene
                {
                    Name = "statistik", Frames = 100, Drive = Keys((40, GameKey.Up), (52, GameKey.Up), (64, GameKey.Enter))
                },
                new PictureScene { Name = "ebene01_start", Frames = 150, Level = "e01_v01" },
                new PictureScene
                {
                    // 12 Sekunden: So lange braucht der Strom, bis alles leuchtet.
                    Name = "strom_da", Frames = 720, Level = "e01_v01", Edits = new[] { PictureEdits.NoTasks("e01_v01") }
                },
                Weather("blizzard"),
                Weather("regen"),
                Weather("bewoelkt"),
                Weather("sonne"),
                new PictureScene { Name = "revier", Frames = 100, Level = "e01_v01", Edits = At("e01_v01", (2232, 800), (2290, 800)) },
                new PictureScene
                {
                    Name = "klontank", Frames = 200, Level = "e03_v01", Edits = At("e03_v01", (2136, 330), (2090, 340)),
                    Drive = (app, raw, frame) => PicturePilot.Shoot(app, raw, new Vec2(2184f, 216f))
                },
                new PictureScene
                {
                    // Beide stehen absichtlich im Hafenwasser: Dort finden andere Vorfälle keinen Platz, also kommt die Streife.
                    Name = "fahrzeug", Frames = 3090, Level = "e05_v01",
                    Edits = new[] { StartPlaces.Move("e05_v01", (1500, 1344), (1560, 1344)), PictureEdits.EarlyIncidents() }
                },
                Look("fruehling", "e02_v01", 1512, 1080),
                Look("sommer", "e03_v01", 1656, 1080),
                Look("herbst", "e04_v01", 1800, 1080),
                Look("sommer_regen", "e03_v01", 1656, 1080, PictureEdits.SeasonWeather("summer", "platzregen")),
                Look("sommer_gewitter", "e03_v01", 1656, 1080, PictureEdits.SeasonWeather("summer", "sommergewitter")),
                Look("herbst_nebel", "e04_v01", 1800, 1080, PictureEdits.SeasonWeather("autumn", "herbstnebel")),
                Look("turm_lobby", "e10_lobby_v01", 1150, 300),
                Look("turm_sicherheit", "e10_security_v01", 1100, 350),
                Look("turm_panorama", "e10_panorama_v01", 1340, 470),
                Look("turm_kern", "e10_core_v01", 1150, 350),
                new PictureScene { Name = "auftritt", Frames = 60, Level = "e06_v01", Edits = At("e06_v01", (1600, 2100), (1560, 1900)) },
                // Kampf und Bosse halten auf einer Ansage. Trifft ein Bild sie nach neuen Werten nicht mehr: Frames anpassen.
                new PictureScene
                {
                    Name = "ebene01_kampf", Frames = 148, Level = "e01_v01", Edits = At("e01_v01", (2100, 760), (2060, 800)), Drive = fight
                },
                new PictureScene
                {
                    Name = "geteilt", Frames = 300, Level = "e02_v01", Edits = At("e02_v01", (1576, 640), (2888, 1704)), Drive = fight
                },
                new PictureScene { Name = "pause", Frames = 330, Level = "e02_v01", Drive = Keys((280, GameKey.Escape)) },
                new PictureScene { Name = "rast", Frames = 420, NeedsRest = true, Drive = Rest(1000) },
                new PictureScene { Name = "rast_wahl", Frames = 500, NeedsRest = true, Drive = Rest(400) },
                new PictureScene
                {
                    Name = "ebene06_boss", Frames = 187, Level = "e06_v01", Edits = At("e06_v01", (1600, 2100), (1560, 1900)), Drive = fight
                },
                new PictureScene { Name = "ebene09", Frames = 200, Level = "e09_v01" },
                new PictureScene
                {
                    Name = "ebene10_boss", Frames = 181, Level = "e10_v01", Edits = At("e10_v01", (1992, 860), (1900, 860)), Drive = fight
                },
                new PictureScene
                {
                    Name = "messung_eine_ansicht", Frames = 720, Level = "e05_v01", Edits = At("e05_v01", (2328, 700), (2280, 700)),
                    Drive = fight, IsMeasured = true
                },
                new PictureScene
                {
                    Name = "messung_geteilt", Frames = 720, Level = "e08_v01", Edits = At("e08_v01", (2700, 1400), (1128, 1800)),
                    Drive = fight, IsMeasured = true, ScreenMode = "split"
                }
            };
        }

        private static ContentEdit[] At(string level, (int X, int Y) big, (int X, int Y) small)
        {
            return new[] { StartPlaces.Move(level, big, small) };
        }

        // Beide stehen nebeneinander an diesem Ort und tun nichts; nach vier Sekunden ist das Ebenen-Schild weg.
        private static PictureScene Look(string name, string level, int x, int y, params ContentEdit[] edits)
        {
            var all = new List<ContentEdit>(edits) { StartPlaces.Move(level, (x, y), (x + 60, y)) };
            return new PictureScene { Name = name, Frames = 240, Level = level, Edits = all.ToArray() };
        }

        private static PictureScene Weather(string state)
        {
            return new PictureScene
            {
                Name = "wetter_" + state, Frames = 100, Level = "e01_v01",
                Edits = new[] { StartPlaces.Move("e01_v01", (2100, 760), (2060, 800)), PictureEdits.Weather(state) }
            };
        }

        private static Action<GameApp, RawInput, int> Keys(params (int At, GameKey Key)[] taps)
        {
            return (app, raw, frame) => Array.ForEach(taps, tap => PicturePilot.Tap(raw, frame, tap.At, tap.Key));
        }

        // Fortsetzen, beide melden sich an und sind bereit; danach reden die Brüder. Ein später Druck auf Esc überspringt es.
        private static Action<GameApp, RawInput, int> Rest(int skipAt)
        {
            return Keys((40, GameKey.Enter), (80, GameKey.Enter), (110, GameKey.Enter), (130, GameKey.None), (160, GameKey.None),
                (skipAt, GameKey.Escape));
        }
    }
}
