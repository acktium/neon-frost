using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Tools.Audio;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Prüft nur die Klangdateien, ohne sie abzuspielen.</summary>
    internal sealed class SoundsCommand : ICommand
    {
        public string Name => "sounds";
        public string Summary => "prüft alle Klangdateien auf Pegel, Übersteuerung, Randklick und Naht";

        public int Run(string[] args, ToolContext context)
        {
            ContentDb content = ToolContent.Load(context);
            if (content == null)
            {
                return 1;
            }

            List<Finding> findings = SoundCheck.Run(content, context.ContentFolder, out int count);
            foreach (Finding finding in findings)
            {
                context.Out.WriteLine(finding.Format());
            }

            context.Out.WriteLine(count + " Klangdateien gemessen, " + findings.Count + " Funde.");
            return findings.Count == 0 ? 0 : 1;
        }
    }
}
