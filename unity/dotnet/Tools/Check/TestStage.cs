using System;
using System.Collections.Generic;
using System.IO;

namespace NeonFrost.Tools.Check
{
    /// <summary>
    /// Stufe 4: führt alle Tests aus. Laden die Inhalte nicht, bleiben die Inhaltstests weg, und was sonst scheitert, erscheint
    /// als ein Fund mit wenigen Namen: Ein Tippfehler in einer Waffe wirft sonst Hunderte Tests um und verdeckt sich selbst.
    /// </summary>
    internal sealed class TestStage : IStage
    {
        private const string WithoutContentTests = "FullyQualifiedName!~NeonFrost.Core.Tests.Content.";

        /// <summary>So lässt sich die Stufe ohne Zeitgrenze nachholen.</summary>
        public const string ByHand = "dotnet test dotnet/Core.Tests, dann dotnet test dotnet/Presentation.Tests, "
            + "dann dotnet test dotnet/Tools.Tests";

        private readonly BuildStage build;
        private readonly ContentStage content;

        public TestStage(BuildStage build, ContentStage content)
        {
            this.build = build;
            this.content = content;
        }

        public string Title => "Tests";

        public void Run(ToolContext context, CheckReport report)
        {
            if (!build.Succeeded)
            {
                report.Skip("Übersprungen, weil der Bau gescheitert ist.");
                return;
            }

            var arguments = new List<string> { "test", "NeonFrost.Pruefung.slnf", "--no-build", "--nologo" };
            if (content.Failed)
            {
                arguments.Add("--filter");
                arguments.Add(WithoutContentTests);
                report.Note("Inhaltstests ausgelassen, weil die Inhalte Fehler haben. Behebe zuerst die Meldungen oben.");
            }

            int minutes = TimeLimit.Minutes;
            ProcessResult result = ProcessRunner.RunLimited(context.DotnetFolder, minutes, arguments.ToArray());
            TestSummary summary = TestOutput.Parse(result.Lines);
            AddFailures(summary, content.Failed, report);
            int expected = Directory.GetDirectories(context.DotnetFolder, "*.Tests").Length;
            if (result.IsTimedOut)
            {
                report.Add(TimeLimit.Exceeded("Tests", minutes, ByHand));
            }
            else if (summary.Failures.Count == 0 && (result.ExitCode != 0 || summary.Assemblies != expected))
            {
                report.Add(new Finding("TEST", "Tests sind nicht vollständig gelaufen", "dotnet", 0,
                    summary.Assemblies + " von " + expected + " Testprojekten haben ein Ergebnis gemeldet (Exit-Code "
                    + result.ExitCode + ").", "Führe \"dotnet test\" in unity/dotnet aus und lies die ganze Ausgabe."));
            }

            report.Note(summary.Passed + " Tests bestanden, " + summary.Failures.Count + " gescheitert, " + summary.Skipped
                + " übersprungen.");
        }

        /// <summary>Meldet jeden gescheiterten Test einzeln; bei kaputten Inhalten alle zusammen als vermutliche Folge.</summary>
        internal static void AddFailures(TestSummary summary, bool isContentBroken, CheckReport report)
        {
            const int MaxNames = 5;
            if (!isContentBroken || summary.Failures.Count == 0)
            {
                report.AddAll(summary.Failures);
                return;
            }

            var names = new List<string>();
            for (int i = 0; i < summary.Failures.Count && i < MaxNames; i++)
            {
                names.Add(summary.Failures[i].Title);
            }

            report.Add(new Finding("FOLGE", summary.Failures.Count + " Tests gescheitert, vermutlich nur als Folge der Inhaltsfehler",
                "dotnet", 0, string.Join("\n           ", names) + (summary.Failures.Count > MaxNames ? "\n           ..." : ""),
                "Behebe zuerst die Meldungen der Stufe Inhalte und prüfe dann noch einmal. Diese Tests nicht anfassen."));
        }
    }
}
