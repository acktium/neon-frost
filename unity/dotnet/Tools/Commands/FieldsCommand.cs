using System.IO;
using System.Text;
using NeonFrost.Core.Content;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Erzeugt docs/felder.md aus dem, was die Inhaltsleser wirklich lesen.</summary>
    internal sealed class FieldsCommand : ICommand
    {
        public string Name => "fields";
        public string Summary => "schreibt docs/felder.md mit allen JSON-Feldern";

        public int Run(string[] args, ToolContext context)
        {
            LoadOutcome outcome = ContentLoaderBridge.Load(context.ContentFolder);
            if (outcome.State != LoadState.Loaded)
            {
                context.Out.WriteLine(outcome.Message);
                return outcome.State == LoadState.Failed ? 1 : 0;
            }

            if (outcome.Problems.Count > 0)
            {
                context.Out.WriteLine(outcome.Problems.Format());
                context.Out.WriteLine("docs/felder.md bleibt unverändert, bis alle Inhalte fehlerfrei laden.");
                return 1;
            }

            if (outcome.Catalog == null || outcome.Catalog.Fields.Count == 0)
            {
                context.Out.WriteLine("Felder: Noch kein Inhalt meldet Felder an; docs/felder.md wurde nicht geschrieben.");
                return 0;
            }

            string path = Path.Combine(context.UnityRoot, "docs", "felder.md");
            File.WriteAllText(path, FieldCatalogText.Write(outcome.Catalog), new UTF8Encoding(false));
            context.Out.WriteLine("docs/felder.md geschrieben: " + outcome.Catalog.Fields.Count + " Felder.");
            return 0;
        }
    }
}
