using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Diagnose;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Tools.Preview;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Spielt ein Stück der Partie ohne Fenster und legt das letzte Bild als PNG ab. Mit --kampf läuft Kai zum nächsten
    /// Gegner und schießt, mit --ansage endet es bei der ersten sichtbaren Ansage, mit --winter ist auf jeder
    /// Ebene Winter. --ort setzt die Brüder auf
    /// der mit --karte genannten Karte an diese Stelle (Weltpixel). Aufruf:
    /// preview --ebene 3 [--etage 2] --schritte 300 --split --out bild.png [--karte e03_v02] [--klassen tank,pyro] [--kampf] [--ansage]
    /// [--zoom x120] [--winter] [--ort 1200,900]
    /// </summary>
    internal sealed class PreviewCommand : ICommand
    {
        private const float FrameSeconds = 1f / 60f;

        public string Name => "preview";
        public string Summary => "zeichnet ein Bild der Partie als PNG (--ebene, --schritte, --split, --kampf, --out)";

        public int Run(string[] args, ToolContext context)
        {
            if (!TryParse(args, out Dictionary<string, string> options, out string problem))
            {
                context.Out.WriteLine(problem);
                return 2;
            }

            ContentLoadResult content = ContentLoader.Load(SourceOf(options, context));
            if (content.Db == null)
            {
                context.Out.WriteLine(content.Problems.Format());
                return 1;
            }

            string[] classes = Get(options, "klassen", "runner,ghost").Split(',');
            foreach (string name in classes)
            {
                if (name.Length > 0 && !content.Db.Classes.Contains(name))
                {
                    context.Out.WriteLine("Die Klasse \"" + name + "\" gibt es nicht. Es gibt: "
                        + string.Join(", ", content.Db.Classes.Ids) + ".");
                    return 2;
                }
            }

            var start = new StartOptions
            {
                StartFloor = Number(options, "ebene", 1), StartStage = Number(options, "etage", 0), Level = Get(options, "karte", ""),
                Seed = (ulong)Number(options, "start", 1), BigClass = classes[0],
                SmallClass = classes.Length > 1 ? classes[1] : "", SkipsMenus = true
            };

            // Die Partie beginnt schon im Konstruktor; was für den Lauf gilt, muss vorher feststehen.
            var settings = new AppSettings(content.Db);
            settings.Set("seasons", options.ContainsKey("winter") ? "winter" : "journey");
            var app = new GameApp(content.Db, new MemorySaveStore(), settings, start);
            app.Settings.Set("screen", options.ContainsKey("split") ? "split" : "dyn");
            if (options.TryGetValue("zoom", out string zoom))
            {
                app.Settings.Set("zoom", zoom);
            }

            Play(app, Number(options, "schritte", 120), options.ContainsKey("kampf"), options.ContainsKey("ansage"));
            Save(app, context, Get(options, "out", "vorschau.png"));
            return 0;
        }

        private static IContentSource SourceOf(Dictionary<string, string> options, ToolContext context)
        {
            var source = new DirectoryContentSource(context.ContentFolder);
            string[] place = Get(options, "ort", "").Split(',');
            return place.Length == 2 && int.TryParse(place[0], out int x) && int.TryParse(place[1], out int y)
                ? StartPlaces.Edit(source, StartPlaces.Move(Get(options, "karte", ""), (x - 40, y), (x + 40, y)))
                : source;
        }

        private static void Play(GameApp app, int steps, bool fights, bool waitsForAttack)
        {
            var raw = new RawInput();
            var pilot = new PreviewPilot();
            for (int i = 0; i < Math.Max(1, steps); i++)
            {
                pilot.Drive(app, raw, fights);
                app.Update(raw, FrameSeconds);
                if (waitsForAttack && ShowsAttack(app))
                {
                    return;
                }
            }
        }

        // Wahr, sobald eine weit fortgeschrittene Ansage im Bild steht.
        private static bool ShowsAttack(GameApp app)
        {
            foreach (Npc npc in app.Session.Floor.Npcs)
            {
                AttackPlan plan = npc.Brain.Plan;
                if (plan != null && plan.Progress > 0.6f && app.Frame.View(0).VisibleWorld.Contains(npc.Pos))
                {
                    return true;
                }
            }

            return false;
        }

        private static void Save(GameApp app, ToolContext context, string path)
        {
            var pictures = new PictureStore(Path.Combine(context.ContentFolder, "sprites"));
            PngFile.Write(path, new PlanRenderer(app.Sprites, pictures).Render(app.Frame));
            for (int i = 0; i < app.Frame.ViewCount; i++)
            {
                ViewPlan view = app.Frame.View(i);
                context.Out.WriteLine("Ansicht " + (i + 1) + ": " + view.Sprites.Count + " Bilder, " + view.Lights.Count
                    + " Lichter, Zoom " + view.Zoom.ToString("0.00", CultureInfo.InvariantCulture));
            }

            foreach (string missing in pictures.Missing)
            {
                context.Out.WriteLine("BILD FEHLT: " + missing);
            }

            context.Out.WriteLine("Geschrieben: " + Path.GetFileName(path) + " (Karte " + app.Session.Floor.Level.Id + ", Schritt "
                + app.Session.Floor.Tick + ")");
        }

        private static bool TryParse(string[] args, out Dictionary<string, string> options, out string problem)
        {
            options = new Dictionary<string, string>(StringComparer.Ordinal);
            problem = "";
            const string Known = " ebene etage schritte split out karte klassen kampf ansage zoom start winter ort ";
            for (int i = 0; i < args.Length; i++)
            {
                string name = args[i].StartsWith("--", StringComparison.Ordinal) ? args[i].Substring(2) : "";
                if (name.Length == 0 || !Known.Contains(" " + name + " ", StringComparison.Ordinal))
                {
                    problem = "Unbekannte Angabe: " + args[i] + ". Bekannt sind:" + Known.Replace(" ", " --").TrimEnd('-', ' ');
                    return false;
                }

                bool hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
                options[name] = hasValue ? args[++i] : "";
            }

            return true;
        }

        private static string Get(Dictionary<string, string> options, string name, string fallback)
        {
            return options.TryGetValue(name, out string value) && value.Length > 0 ? value : fallback;
        }

        private static int Number(Dictionary<string, string> options, string name, int fallback)
        {
            return int.TryParse(Get(options, name, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                ? value
                : fallback;
        }
    }
}
