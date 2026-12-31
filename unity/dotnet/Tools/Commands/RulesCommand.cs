using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Prüft nur die Regeln A1 bis A16 in den Quelltexten: wenige Sekunden, für zwischendurch.</summary>
    internal sealed class RulesCommand : ICommand
    {
        public string Name => "rules";
        public string Summary => "prüft nur die Regeln der Quelltexte, wenige Sekunden (ersetzt PRUEFEN.bat nicht)";

        public int Run(string[] args, ToolContext context)
        {
            var report = new CheckReport(context.Out);
            CheckRun.Run(new IStage[] { new RuleStage() }, context, report);
            context.Out.WriteLine(report.ErrorCount == 0
                ? "REGELN: ohne Fehler. Bau, Inhalte und Tests prüft PRUEFEN.bat."
                : "REGELN: " + report.ErrorCount + " Fehler.");
            return report.ErrorCount == 0 ? 0 : 1;
        }
    }
}
