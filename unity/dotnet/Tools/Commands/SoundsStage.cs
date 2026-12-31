using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Tools.Audio;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Stufe, die jede Klangdatei auf Pegel, Übersteuerung, Randklick, Naht und Länge prüft.</summary>
    internal sealed class SoundsStage : IStage
    {
        public string Title => "Klänge";

        public void Run(ToolContext context, CheckReport report)
        {
            ContentLoadResult loaded = ContentLoader.Load(new DirectoryContentSource(context.ContentFolder));
            if (loaded.Db == null)
            {
                report.Skip("Klänge werden erst geprüft, wenn die Inhalte fehlerfrei sind.");
                return;
            }

            List<Finding> findings = SoundCheck.Run(loaded.Db, context.ContentFolder, out int count);
            foreach (Finding finding in findings)
            {
                report.Add(finding);
            }

            report.Note(count + " Klangdateien gemessen. Ob sie gut klingen, hört nur ein Mensch.");
        }
    }
}
