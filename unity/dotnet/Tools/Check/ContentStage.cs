using NeonFrost.Core.Content;
using NeonFrost.Core.Registry;

namespace NeonFrost.Tools.Check
{
    /// <summary>Stufe 3: lädt alle Inhalte genau so, wie es das Spiel tut.</summary>
    internal sealed class ContentStage : IStage
    {
        public string Title => "Inhalte";
        public bool Failed { get; private set; }

        public void Run(ToolContext context, CheckReport report)
        {
            LoadOutcome outcome = ContentLoaderBridge.Load(context.ContentFolder);
            Failed = outcome.State == LoadState.Failed || outcome.Problems.Count > 0;
            if (outcome.State == LoadState.Failed)
            {
                report.Add(new Finding("INHALT", "Inhalte lassen sich nicht laden", "Content", 0, outcome.Message,
                    "Gib deinem Agenten diese Meldung."));
                return;
            }

            if (outcome.State == LoadState.NoLoader)
            {
                report.Skip(outcome.Message);
                return;
            }

            foreach (ContentProblem problem in outcome.Problems)
            {
                var summary = new Finding(problem.Id, problem.Title, "Content/" + problem.File, problem.Line, problem.Actual,
                    problem.Remedy);
                report.Add(summary, problem.Format());
            }

            report.Note(outcome.Message);
            foreach (string line in ProgrammedReport.Missing())
            {
                report.Note(line);
            }
        }
    }
}
