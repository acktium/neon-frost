using NeonFrost.Tools;
using NeonFrost.Tools.Check;

namespace NeonFrost.Start
{
    /// <summary>Übersetzt das Programm Tools; Kern und Presentation sind da schon gebaut.</summary>
    internal sealed class ToolsBuildStage : IStage
    {
        private readonly string project;

        public ToolsBuildStage(string project)
        {
            this.project = project;
        }

        public string Title => "Werkzeuge bauen";
        public bool Succeeded { get; private set; }

        public void Run(ToolContext context, CheckReport report)
        {
            ProcessResult result = ProcessRunner.RunDotnet(context.DotnetFolder, "build", project, "-v", "q", "--nologo",
                BuildStage.GermanCompiler);
            Succeeded = result.ExitCode == 0;
            if (!Succeeded)
            {
                report.AddBlocking(BuildOutput.Parse(result.Lines, context.UnityRoot));
            }
        }
    }
}
