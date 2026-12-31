using System.IO;
using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>Legt einen Inhalt als Kopie seiner Vorlage an, prüft ihn sofort und nennt die nächsten Schritte.</summary>
    internal static class ContentCreator
    {
        public static int Run(ContentKind kind, string id, string variant, ToolContext context)
        {
            ContentTemplate template = FindTemplate(kind, variant);
            if (template == null)
            {
                context.Out.WriteLine("Die Vorlage \"" + variant + "\" gibt es für " + kind.Name + " nicht. Erlaubt: "
                    + Variants(kind) + ".");
                return 2;
            }

            string refusal = IdCheck.Refusal(context.ContentFolder, kind, id);
            if (refusal != null)
            {
                context.Out.WriteLine(refusal);
                return 2;
            }

            string file = kind.Folder + "/" + id + ".json";
            File.Copy(Path.Combine(context.ContentFolder, "_vorlagen", template.File + ".json"), Path.Combine(context.ContentFolder, file));
            context.Out.WriteLine("Angelegt: Content/" + file + " (" + kind.German + ", Kopie der Vorlage " + template.File + ")");
            if (kind.Templates.Count > 1)
            {
                context.Out.WriteLine("Es gibt mehrere Vorlagen, als Zusatz hinter der Kennung: " + Variants(kind) + ".");
            }

            string hint = IdCheck.GermanHint(id);
            if (hint != null)
            {
                context.Out.WriteLine(hint);
            }

            bool isClean = ReportProblems(file, context);
            WriteSteps(kind, id, file, context);
            return isClean ? 0 : 1;
        }

        private static ContentTemplate FindTemplate(ContentKind kind, string variant)
        {
            foreach (ContentTemplate template in kind.Templates)
            {
                if (template.Variant == variant || variant.Length == 0)
                {
                    return template;
                }
            }

            return null;
        }

        private static string Variants(ContentKind kind)
        {
            var names = new string[kind.Templates.Count];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = kind.Templates[i].Variant.Length == 0 ? "ohne Zusatz" : kind.Templates[i].Variant;
            }

            return string.Join(", ", names);
        }

        // Fehler in anderen Dateien werden nur gezählt: Sie waren vorher schon da und verwirren hier.
        private static bool ReportProblems(string file, ToolContext context)
        {
            int others = 0;
            bool isClean = true;
            foreach (ContentProblem problem in ContentLoader.Load(new DirectoryContentSource(context.ContentFolder)).Problems)
            {
                if (problem.File == file)
                {
                    isClean = false;
                    context.Out.WriteLine(problem.Format());
                }
                else
                {
                    others++;
                }
            }

            context.Out.WriteLine(isClean ? "Geprüft: lädt ohne Fehler." : "Die neue Datei lädt noch nicht. Behebe "
                + "zuerst die Meldungen oben.");
            if (others > 0)
            {
                context.Out.WriteLine("Achtung: In anderen Dateien stecken " + others + " Fehler. PRUEFEN.bat zeigt sie.");
            }

            return isClean;
        }

        private static void WriteSteps(ContentKind kind, string id, string file, ToolContext context)
        {
            context.Out.WriteLine();
            context.Out.WriteLine("Nächste Schritte:");
            int number = 1;
            context.Out.WriteLine(number++ + ". Öffne Content/" + file + " und ändere Name, Texte und Zahlen. Was jedes Feld bedeutet: "
                + "docs/felder.md, Abschnitt \"" + kind.Folder + "\".");
            foreach (string step in kind.Steps)
            {
                context.Out.WriteLine(number++ + ". " + step);
            }

            context.Out.WriteLine(number++ + ". Ansehen: " + ExplainCall(kind, id));
            context.Out.WriteLine(number + ". PRUEFEN.bat - die letzte Zeile darf nicht mit FEHLER beginnen.");
            if (kind.Recipe.Length > 0)
            {
                context.Out.WriteLine("Ausführlich: rezepte/" + kind.Recipe + ".md");
            }
        }

        private static string ExplainCall(ContentKind kind, string id)
        {
            return "dotnet run --project dotnet/Tools -- explain " + kind.Name + " " + id;
        }
    }
}
