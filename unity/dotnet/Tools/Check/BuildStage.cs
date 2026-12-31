using System.Collections.Generic;

namespace NeonFrost.Tools.Check
{
    /// <summary>Stufe 2: übersetzt Kern, Presentation und Tests.</summary>
    internal sealed class BuildStage : IStage
    {
        // Ohne das Projekt Tools: Dieses Programm läuft gerade und kann sich nicht selbst überschreiben.
        private const string Projects = "NeonFrost.Pruefung.slnf";

        /// <summary>Meldungen des Compilers auf Deutsch; alles andere bleibt englisch, weil es ausgewertet wird.</summary>
        public const string GermanCompiler = "-p:PreferredUILang=de-DE";

        /// <param name="isDone">Wahr, wenn schon das Startprogramm gebaut hat; dann wird diese Stufe nicht mehr ausgeführt.</param>
        public BuildStage(bool isDone = false)
        {
            Succeeded = isDone;
        }

        public string Title => "Bauen";
        public bool Succeeded { get; private set; }

        public void Run(ToolContext context, CheckReport report)
        {
            ProcessResult result = ProcessRunner.RunDotnet(context.DotnetFolder, "build", Projects, "-v", "q", "--nologo",
                GermanCompiler);
            if (result.ExitCode == 0)
            {
                Succeeded = true;
                return;
            }

            IReadOnlyList<Finding> findings = BuildOutput.Parse(result.Lines, context.UnityRoot);
            report.AddBlocking(findings);
        }
    }
}
