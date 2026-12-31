using System.Collections.Generic;
using NeonFrost.Tools;
using NeonFrost.Tools.Check;

namespace NeonFrost.Start
{
    /// <summary>
    /// Der erste Teil der Prüfung: Regeln suchen, bauen. Danach übernimmt "Tools check" den Rest. Scheitert der Bau, gibt es kein
    /// brauchbares Tools; dann endet die Prüfung hier und nennt die erste schuldige Datei.
    /// </summary>
    internal static class PreCheck
    {
        private const string ToolsProject = "Tools/Tools.csproj";

        public static int Run(string[] args, ToolContext context)
        {
            if (args.Length > 1 || args.Length == 1 && args[0] != Handover.Full)
            {
                context.Out.WriteLine("Unbekannter Zusatz \"" + string.Join(" ", args) + "\". Erlaubt ist nur: " + Handover.Full + ". "
                    + TimeLimit.Help);
                return 2;
            }

            var report = new CheckReport(context.Out);
            var build = new BuildStage();
            var tools = new ToolsBuildStage(ToolsProject);
            CheckRun.Run(new IStage[] { new RuleStage(), build }, context, report);
            if (build.Succeeded)
            {
                CheckRun.Run(new IStage[] { tools }, context, report);
            }

            if (!tools.Succeeded)
            {
                context.Out.WriteLine("NICHT geprüft: Inhalte, Tests und alles Weitere. Dafür muss der Code zuerst übersetzen.");
                return report.Finish();
            }

            context.Out.Flush();
            var command = new List<string> { "run", "--no-build", "--project", ToolsProject, "--", "check", Handover.Write(report) };
            command.AddRange(args);
            return ProcessRunner.RunDotnetAttached(context.DotnetFolder, command.ToArray());
        }
    }
}
