using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Content;
using NeonFrost.Tools.Authoring;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Zeigt einen Inhalt auf Deutsch: alle Felder mit Einheit und Grenzen, abgeleitete Werte und wo er benutzt wird.</summary>
    internal sealed class ExplainCommand : ICommand
    {
        private const int MaxShownFiles = 15;

        public string Name => "explain";
        public string Summary => "erklärt einen Inhalt: explain weapon smg, explain tuning combat";

        public int Run(string[] args, ToolContext context)
        {
            ContentKind kind = args.Length > 0 ? ContentKindList.Find(args[0]) : null;
            if (kind == null || args.Length != 2)
            {
                context.Out.WriteLine("So geht es: explain <art> <kennung>, zum Beispiel: explain weapon smg");
                context.Out.WriteLine("Arten: " + ContentKindList.Names(false));
                if (kind != null)
                {
                    context.Out.WriteLine("Kennungen von " + kind.Name + ": " + string.Join(", ", IdsOf(kind, context)));
                }

                return 2;
            }

            string id = args[1];
            string file = kind.Folder + "/" + id + ".json";
            if (IdsOf(kind, context).IndexOf(id) < 0)
            {
                string near = Suggestion.Find(id, IdsOf(kind, context));
                context.Out.WriteLine("Content/" + file + " gibt es nicht." + (near == null ? "" : " Meintest du \"" + near + "\"?"));
                context.Out.WriteLine("Es gibt: " + string.Join(", ", IdsOf(kind, context)));
                return 2;
            }

            return Explain(kind, id, file, context);
        }

        private static int Explain(ContentKind kind, string id, string file, ToolContext context)
        {
            var source = new DirectoryContentSource(context.ContentFolder);
            var reading = new ContentReadContext(new FieldCatalog());
            ContentDb db = ContentLoader.Load(source, reading);
            context.Out.WriteLine(kind.German.ToUpperInvariant() + " " + id + "   (Content/" + file + ")");
            bool isBroken = WriteProblems(reading.Problems, file, context.Out);
            JsonValue root = JsonReader.Read(file, source.ReadText(file), new ProblemList());
            if (root == null || root.Kind != JsonKind.Object)
            {
                return 1;
            }

            context.Out.WriteLine();
            context.Out.WriteLine("Felder");
            string catalogKind = kind.Folder == ContentKinds.Tuning ? kind.Folder + "/" + id : kind.Folder;
            new FieldSheet(reading.Catalog, context.Out).Write(root, catalogKind);

            context.Out.WriteLine();
            context.Out.WriteLine("Daraus folgt");
            if (db == null)
            {
                context.Out.WriteLine("  Nicht berechnet: Zuerst müssen alle Inhalte ohne Fehler laden (PRUEFEN.bat).");
            }
            else
            {
                new DerivedValues(db, context.Out).Write(kind, id);
            }

            UnfinishedBlocks.Write(root, context.Out);
            context.Out.WriteLine();
            WriteUses(kind, id, reading.References.Items, context.Out);
            return isBroken ? 1 : 0;
        }

        private static List<string> IdsOf(ContentKind kind, ToolContext context)
        {
            var ids = new List<string>();
            foreach (string path in new DirectoryContentSource(context.ContentFolder).ListFiles(kind.Folder, ".json"))
            {
                ids.Add(Path.GetFileNameWithoutExtension(path));
            }

            return ids;
        }

        private static bool WriteProblems(ProblemList problems, string file, TextWriter output)
        {
            bool isBroken = false;
            foreach (ContentProblem problem in problems)
            {
                if (problem.File == file)
                {
                    isBroken = true;
                    output.WriteLine(problem.Format());
                }
            }

            return isBroken;
        }

        private static void WriteUses(ContentKind kind, string id, IReadOnlyList<KeyReference> references, TextWriter output)
        {
            var files = new List<string>();
            var first = new Dictionary<string, KeyReference>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyReference reference in references)
            {
                if (reference.Key != id || !PointsTo(reference.TargetKind, kind.Folder))
                {
                    continue;
                }

                if (!first.ContainsKey(reference.File))
                {
                    files.Add(reference.File);
                    first.Add(reference.File, reference);
                    counts.Add(reference.File, 0);
                }

                counts[reference.File]++;
            }

            output.WriteLine(files.Count == 0
                ? "Benutzt: in keiner Inhaltsdatei genannt (das Programm kann es trotzdem lesen)"
                : "Benutzt in " + files.Count + (files.Count == 1 ? " Datei" : " Dateien"));
            for (int i = 0; i < files.Count && i < MaxShownFiles; i++)
            {
                KeyReference reference = first[files[i]];
                output.WriteLine("  Content/" + files[i] + ", Zeile " + reference.Line + ", Feld " + reference.Field
                    + (counts[files[i]] > 1 ? " (und " + (counts[files[i]] - 1) + " weitere)" : ""));
            }

            if (files.Count > MaxShownFiles)
            {
                output.WriteLine("  ... und " + (files.Count - MaxShownFiles) + " weitere Dateien");
            }
        }

        private static bool PointsTo(string targetKind, string folder)
        {
            bool isPickup = folder == ContentKinds.Weapons || folder == ContentKinds.Items;
            bool isActor = folder == ContentKinds.Enemies || folder == ContentKinds.Bosses;
            return targetKind == folder || isPickup && targetKind == ContentKinds.Pickups || isActor && targetKind == ContentKinds.Actors;
        }
    }
}
