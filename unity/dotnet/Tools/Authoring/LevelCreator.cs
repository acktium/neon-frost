using System.IO;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>
    /// Legt eine Karte an und trägt sie bei ihrer Ebene ein. Grundlage ist die kleine Vorlage oder, wenn genannt, eine fertige
    /// Karte derselben Ebene. Ebene, Viertel und Aussehen kommen von der ersten Karte der Ebene.
    /// </summary>
    internal static class LevelCreator
    {
        private const string Example = "new level e02_v06 e02_v01";

        private static readonly Regex Shape = new Regex(@"^(?<group>e(?<floor>\d\d)_([a-z]+_)?v)\d\d$", RegexOptions.CultureInvariant);
        private static readonly Regex LevelList = new Regex(@"(""levels""\s*:\s*\[[^\]]*"")(\s*\])", RegexOptions.CultureInvariant);

        public static int Run(string id, string source, ToolContext context)
        {
            Match shape = Shape.Match(id);
            string folder = context.ContentFolder;
            string floorNumber = shape.Groups["floor"].Value;
            string floorFile = Path.Combine(folder, ContentKinds.Floors, floorNumber + ".json");
            string target = Path.Combine(folder, ContentKinds.Levels, id + ".json");
            string origin = source.Length == 0
                ? Path.Combine(folder, "_vorlagen", "levels.json")
                : Path.Combine(folder, ContentKinds.Levels, source + ".json");
            string refusal = !shape.Success
                ? "\"" + id + "\" geht nicht als Kennung einer Karte. Sie heißt e<Ebene>_v<Nummer>, "
                    + "je zwei Ziffern; auf einer Etage e10_core_v02."
                : !File.Exists(floorFile) ? "Die Ebene " + floorNumber + " gibt es nicht: Content/floors/" + floorNumber + ".json fehlt."
                : File.Exists(target) ? "\"" + id + "\" gibt es schon. Nimm die nächste freie Nummer."
                : !File.Exists(origin) ? "Die Karte \"" + source + "\" gibt es nicht."
                : source.Length > 0 && !source.StartsWith("e" + floorNumber + "_") ? "Nimm als Grundlage eine Karte derselben Ebene."
                : "";
            string floorText = refusal.Length == 0 ? File.ReadAllText(floorFile) : "";
            Match list = ListFor(shape.Groups["group"].Value, floorText);
            if (refusal.Length > 0 || !list.Success)
            {
                context.Out.WriteLine(refusal.Length > 0 ? refusal
                    : "In Content/floors/" + floorNumber + ".json fehlt eine Liste levels für diese Karte.");
                context.Out.WriteLine("Zum Beispiel: " + Example);
                return 2;
            }

            string text = File.ReadAllText(origin);
            string sibling = Path.Combine(folder, ContentKinds.Levels, "e" + floorNumber + "_v01.json");
            if (source.Length == 0 && File.Exists(sibling))
            {
                text = TakeOver(text, File.ReadAllText(sibling));
            }

            File.WriteAllText(target, text);
            string longer = list.Groups[1].Value + ", \"" + id + "\"" + list.Groups[2].Value;
            File.WriteAllText(floorFile, floorText.Substring(0, list.Index) + longer + floorText.Substring(list.Index + list.Length));
            WriteSteps(id, floorNumber, source, context);
            return 0;
        }

        // Hat die Ebene Etagen, gibt es mehrere Listen; die richtige enthält schon eine Karte mit demselben Anfang.
        private static Match ListFor(string group, string floorText)
        {
            Match list = LevelList.Match(floorText);
            bool isOnlyOne = !list.NextMatch().Success;
            while (list.Success && !isOnlyOne && !list.Value.Contains("\"" + group))
            {
                list = list.NextMatch();
            }

            return list;
        }

        /// <summary>Setzt Ebene, Viertel und Aussehen der Vorlage auf die Werte einer Karte derselben Ebene.</summary>
        private static string TakeOver(string text, string sibling)
        {
            foreach (string field in new[] { "floor", "district", "theme" })
            {
                var pattern = new Regex("\"" + field + "\"\\s*:\\s*(?<value>\\d+|\"\\w+\")", RegexOptions.CultureInvariant);
                Match found = pattern.Match(sibling);
                if (found.Success)
                {
                    text = pattern.Replace(text, "\"" + field + "\": " + found.Groups["value"].Value, 1);
                }
            }

            return text;
        }

        private static void WriteSteps(string id, string floorNumber, string source, ToolContext context)
        {
            context.Out.WriteLine("Angelegt: Content/levels/" + id + ".json (Kopie "
                + (source.Length == 0 ? "der kleinen Vorlage" : "von " + source) + ") und eingetragen in Content/floors/"
                + floorNumber + ".json.");
            if (source.Length == 0)
            {
                context.Out.WriteLine("Die Vorlage ist nur ein Anfang: Laden, Bar, Baum und mehr fehlen noch, und die "
                    + "Prüfung meldet das. Eine volle Karte als Grundlage nimmt: new level " + id + " e" + floorNumber + "_v01");
            }

            context.Out.WriteLine();
            context.Out.WriteLine("Nächste Schritte:");
            context.Out.WriteLine("1. Ändere name und den Grundriss. Was jedes Feld bedeutet: docs/levelformat.md.");
            context.Out.WriteLine("2. Nach jeder Änderung: dotnet run --project dotnet/Tools -- levels " + id);
            context.Out.WriteLine("3. Durchspielen lassen: dotnet run --project dotnet/Tools -- bot --karte " + id);
            context.Out.WriteLine("4. PRUEFEN.bat - die letzte Zeile darf nicht mit FEHLER beginnen.");
            context.Out.WriteLine("Ausführlich: rezepte/" + (source.Length == 0 ? "karte-neu" : "level") + ".md");
        }
    }
}
