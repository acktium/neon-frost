using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Run;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Lässt den Bot ganze Läufe von Ebene 1 bis zum Ende spielen, mit gefundener Ausrüstung, Rast und Rückfällen. Das prüft,
    /// was einzelne Ebenen nicht zeigen: die Übergänge. Für die Balance zählt es nicht (W-20).
    /// </summary>
    internal sealed class CampaignCommand : ICommand
    {
        private const string Usage = "Aufruf: campaign [--seed s1,s2,s3] [--schritte k je Ebene] [--klassen big,small]";

        public string Name => "campaign";
        public string Summary => "lässt den Bot ganze Läufe spielen (Zusatz: --seed 1,2,3 --schritte k --klassen big,small)";

        public int Run(string[] args, ToolContext context)
        {
            if (!BotOptions.TryRead(args, out BotOptions options, out string problem) || options.Floor > 0 || options.Stage > 0)
            {
                context.Out.WriteLine(problem.Length > 0 ? problem : "Ein ganzer Lauf beginnt immer auf Ebene 1.");
                context.Out.WriteLine(Usage);
                return 2;
            }

            ContentDb content = ToolContent.Load(context);
            if (content == null)
            {
                return 1;
            }

            if (!BotPlay.Accepts(content, options, context))
            {
                return 2;
            }

            bool isStuck = false;
            var campaigns = options.Seeds.AsParallel().AsOrdered()
                .Select(seed => new KeyValuePair<ulong, IReadOnlyList<BotFloorResult>>(seed, BotPlay.Campaign(content, options, seed)));
            foreach (KeyValuePair<ulong, IReadOnlyList<BotFloorResult>> campaign in campaigns)
            {
                context.Out.WriteLine("== Lauf mit Startzahl " + campaign.Key);
                foreach (BotFloorResult result in campaign.Value)
                {
                    context.Out.WriteLine(BotPlay.Describe(result));
                    isStuck |= BotPlay.IsStuck(result);
                }

                int highest = campaign.Value.Where(result => result.IsFloorDone).Select(result => result.Floor)
                    .DefaultIfEmpty(0).Max();
                context.Out.WriteLine("LAUF " + campaign.Key + ": bis einschließlich Ebene " + highest + " geschafft, "
                    + campaign.Value.Count(result => result.Outcome == BotOutcome.Setback) + " Rückfälle.");
            }

            return isStuck ? BotCommand.StuckExitCode : 0;
        }
    }
}
