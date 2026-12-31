using System.Diagnostics;
using NeonFrost.Tools.Commands;

namespace NeonFrost.Tools.Check
{
    /// <summary>
    /// Letzte Stufe: der Unity-Teil. Sie meldet zwei Ergebnisse, damit die Schlusszeile genau sagt, was fehlt: ob der Code zu
    /// Unity passt und ob es davon einen bestandenen Bau gibt.
    /// </summary>
    internal sealed class UnityStage : IStage
    {
        private const string BuildTitle = "Unity-Bau (BAUEN.bat)";

        private readonly bool full;

        public UnityStage(bool full)
        {
            this.full = full;
        }

        public string Title => "Unity-Code";

        public void Run(ToolContext context, CheckReport report)
        {
            var watch = Stopwatch.StartNew();
            bool isCompiled = UnityStageHost.CheckCode(context, report);
            report.End(watch.Elapsed.TotalSeconds);

            report.Begin(BuildTitle);
            report.UnityChecked = UnityStageHost.CheckBuild(context, report) && isCompiled;
            if (full)
            {
                report.Note("Auch \"voll\" baut nicht selbst; das macht nur BAUEN.bat.");
            }
        }
    }
}
