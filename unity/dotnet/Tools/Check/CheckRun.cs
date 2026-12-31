using System.Collections.Generic;
using System.Diagnostics;

namespace NeonFrost.Tools.Check
{
    /// <summary>Führt Stufen nacheinander aus und druckt zu jeder Überschrift, Ergebnis und Dauer.</summary>
    internal static class CheckRun
    {
        public static void Run(IReadOnlyList<IStage> stages, ToolContext context, CheckReport report)
        {
            foreach (IStage stage in stages)
            {
                var watch = Stopwatch.StartNew();
                report.Begin(stage.Title);
                stage.Run(context, report);
                report.End(watch.Elapsed.TotalSeconds);
            }
        }
    }
}
