using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Stufe der Prüfung: lässt den Bot die erste Ebene spielen, mit dem Zusatz voll alle, jeweils mit zwei Startzahlen. Stirbt
    /// er, ist das nur ein Hinweis, denn er spielt schlechter als Menschen. Kommt er nicht weiter oder stürzt das Spiel ab, ist
    /// es ein Fehler. Er läuft als eigenes Programm, damit ein Absturz die Prüfung nicht mitreißt.
    /// </summary>
    internal sealed class BotStage : IStage
    {
        private const string FindingId = "BOT";
        private const string Seeds = "1,2";
        private const int ShortSteps = 14400;

        private readonly BuildStage buildStage;
        private readonly ContentStage contentStage;
        private readonly bool isFull;

        public BotStage(BuildStage buildStage, ContentStage contentStage, bool isFull)
        {
            this.buildStage = buildStage;
            this.contentStage = contentStage;
            this.isFull = isFull;
        }

        public string Title => "Bot";

        public void Run(ToolContext context, CheckReport report)
        {
            if (!buildStage.Succeeded || contentStage.Failed)
            {
                report.Skip("Der Bot spielt erst, wenn Bau und Inhalte in Ordnung sind.");
                return;
            }

            var arguments = new List<string> { "run", "--no-build", "--project", "Tools", "--", "bot", "--seed", Seeds };
            if (!isFull)
            {
                arguments.AddRange(new[] { "--ebene", "1", "--schritte", ShortSteps.ToString(CultureInfo.InvariantCulture) });
            }

            int minutes = TimeLimit.Minutes;
            Judge(ProcessRunner.RunLimited(context.DotnetFolder, minutes, arguments.ToArray()), minutes, report);
        }

        /// <summary>Unterscheidet Zeitlimit, Festhängen und Absturz; ein toter Bot bleibt eine Bemerkung.</summary>
        internal static void Judge(ProcessResult result, int minutes, CheckReport report)
        {
            if (result.IsTimedOut)
            {
                report.Add(TimeLimit.Exceeded("Bot-Läufe", minutes, "dotnet run --project dotnet/Tools -- bot"));
            }
            else if (result.ExitCode != 0 && result.ExitCode != BotCommand.StuckExitCode)
            {
                report.Add(new Finding(FindingId, "Das Spiel stürzt ab, während der Bot spielt", "Assets/NeonFrost/Core", 0,
                    string.Join("\n", result.Lines), "Gib deinem Agenten diese Meldung; der Befehl bot wiederholt es."));
                return;
            }

            foreach (string line in result.Lines)
            {
                if (!BotPlay.SaysStuck(line))
                {
                    report.Note(line);
                    continue;
                }

                report.Add(new Finding(FindingId, "Der Bot kommt nicht weiter", "Content/levels", 0, line,
                    "Sieh dir die genannte Karte an der Stelle an: Ist das offene Ziel zu Fuß erreichbar? Der Befehl bot mit --ebene "
                        + "und --seed wiederholt es. Ist die Karte in Ordnung, liegt es am Bot (Core/Run)."));
            }
        }
    }
}
