using NeonFrost.Core.World;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Prüfstufe Karten: jede Karte ist zu Fuß spielbar. Entfällt, solange die Inhalte nicht laden.</summary>
    internal sealed class LevelsStage : IStage
    {
        public string Title => "Karten";

        /// <summary>Macht aus einem Mangel der Karte einen Fund der Prüfung.</summary>
        public static Finding ToFinding(LevelProblem problem)
        {
            return new Finding("KARTE", problem.Title, "Content/levels/" + problem.Level + ".json", 0,
                problem.Thing + " bei " + problem.Place, problem.Remedy, problem.IsWarning);
        }

        public void Run(ToolContext context, CheckReport report)
        {
            LevelsScan scan = LevelsScan.Run(context.ContentFolder, "");
            if (scan.Hindrance.Length > 0)
            {
                report.Skip(scan.Hindrance);
                return;
            }

            foreach (LevelProblem problem in scan.Found)
            {
                report.Add(ToFinding(problem));
            }

            report.Note(scan.LevelCount + " Karten auf Erreichbarkeit und Pflichtinhalte geprüft, " + scan.ErrorCount + " Fehler.");
        }
    }
}
