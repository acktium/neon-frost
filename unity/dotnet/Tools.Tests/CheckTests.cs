using System;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Commands;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft Ergebniszeile, Auswertung der dotnet-Ausgaben, Lader-Anschluss und Feldliste.</summary>
    public sealed class CheckTests
    {
        private static readonly Finding Error = new Finding("A2", "t", "Assets/a.cs", 3, "x", "y");
        private static readonly Finding Warning = new Finding("A2", "t", "Assets/b.cs", 0, "x", "y", true);

        private static string LastLine(Action<CheckReport> fill, int expectedExitCode)
        {
            var output = new StringWriter();
            var report = new CheckReport(output);
            report.Begin("Probe");
            fill(report);
            report.End(0.1d);
            Assert.AreEqual(expectedExitCode, report.Finish());
            return output.ToString().TrimEnd().Split('\n').Last().TrimEnd('\r');
        }

        [Test]
        public void LastLineIsOneOfThree()
        {
            Assert.AreEqual("TEILWEISE GEPRÜFT: Spielregeln gut, Unity-Teil NICHT geprüft", LastLine(r => r.Add(Warning), 0));
            Assert.AreEqual("ALLES GUT", LastLine(r => r.UnityChecked = true, 0));
            Assert.AreEqual("FEHLER (2) - zuerst: A2 in Assets/a.cs", LastLine(r => r.AddAll(new[] { Warning, Error, Error }), 1));
        }

        [Test]
        public void BuildErrorsAreListedOnceAndWithoutUserPath()
        {
            string root = Path.Combine("X:", "geheim", "unity");
            string file = Path.Combine(root, "Assets", "NeonFrost", "Core", "A.cs");
            string line = file + "(12,5): error CS1002: ; expected [" + Path.Combine(root, "dotnet", "Core", "Core.csproj") + "]";
            Finding finding = BuildOutput.Parse(new[] { line, "  " + line, "Build FAILED." }, root).Single();
            Assert.AreEqual(("CS1002", "Assets/NeonFrost/Core/A.cs", 12, "; expected"),
                (finding.Id, finding.File, finding.Line, finding.Actual));
            Assert.That(finding.Remedy, Does.Contain("Strichpunkt"));
            Assert.AreEqual("BAU", BuildOutput.Parse(new[] { "seltsam" }, root).Single().Id);
        }

        [TestCase("Zugriff auf \"C:/Program Files/dotnet/sdk/x.dll\" verweigert", "Zugriff auf \"x.dll\" verweigert")]
        [TestCase("/opt/dotnet/a.targets(3,1)", "a.targets(3,1)")]
        [TestCase("X:\\geheim\\unity\\Assets\\A.cs fehlt", "Assets/A.cs fehlt")]
        [TestCase("Erwartet: a/b oder c://", "Erwartet: a/b oder c://")]
        public void PathsOutsideTheProjectShrinkToTheFileName(string text, string expected)
        {
            Assert.AreEqual(expected, BuildOutput.HidePaths(text, "X:\\geheim\\unity"));
        }

        [Test]
        public void SkippedStagesAreNamedInTheLastLine()
        {
            var output = new StringWriter();
            var report = new CheckReport(output);
            foreach (string title in new[] { "Level", "Bot" })
            {
                report.Begin(title);
                new MissingStage(title, "x").Run(null, report);
                report.End(0d);
            }

            report.UnityChecked = true;
            Assert.AreEqual(0, report.Finish());
            Assert.That(output.ToString().TrimEnd(), Does.EndWith("TEILWEISE GEPRÜFT: ohne Fehler, aber NICHT geprüft: Level, Bot"));
        }

        [Test]
        public void ManyWarningsNeverHideAnError()
        {
            var output = new StringWriter();
            var report = new CheckReport(output);
            report.Begin("Probe");
            report.AddAll(Enumerable.Repeat(Warning, 50));
            report.Add(Error);
            report.End(0d);
            Assert.That(output.ToString(), Does.Contain("Assets/a.cs").And.Contain("und 44 weitere Warnungen zu A2"));
        }

        [Test]
        public void HandoverCarriesCountAndFirstError()
        {
            var first = new CheckReport(new StringWriter());
            first.AddAll(new[] { Error, Error });
            Assert.AreEqual("FEHLER (3) - zuerst: A2 in Assets/a.cs", LastLine(report =>
            {
                Handover.Read(Handover.Write(first), report);
                report.Add(new Finding("TEST", "t", "dotnet/x.cs", 0, "x", "y"));
            }, 1));
            LastLine(report => Handover.Read(Handover.Write(new CheckReport(new StringWriter())), report), 0);
        }

        [Test]
        public void BuildErrorComesBeforeEarlierRuleErrors()
        {
            Assert.AreEqual("FEHLER (2) - zuerst: CS1002 in Assets/b.cs", LastLine(report =>
            {
                report.Add(Error);
                report.AddBlocking(new[] { new Finding("CS1002", "t", "Assets/b.cs", 1, "x", "y") });
            }, 1));
        }

        [Test]
        public void EveryStageAndCommandIsListed()
        {
            Type[] all = typeof(IStage).Assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract).ToArray();
            string[] stages = StageList.Create(true, false).Select(stage => stage.GetType().Name).ToArray();
            string[] commands = CommandList.All().Select(command => command.GetType().Name).ToArray();
            foreach (Type type in all)
            {
                if (typeof(IStage).IsAssignableFrom(type) && type != typeof(MissingStage))
                {
                    Assert.That(stages, Does.Contain(type.Name), "Ergänze in Tools/Check/StageList.cs: new " + type.Name + "()");
                }

                if (typeof(ICommand).IsAssignableFrom(type))
                {
                    Assert.That(commands, Does.Contain(type.Name), "Ergänze in Tools/Commands/CommandList.cs: new " + type.Name + "()");
                }
            }
        }

        [Test]
        public void TestOutputIsSummarized()
        {
            string[] output =
            {
                "  Failed Adds(1,2) [12 ms]",
                "  Error Message:",
                "     Expected: 3",
                "  But was:  4",
                "  Stack Trace:",
                "     at X.Adds() in /dotnet/Core.Tests/AddTests.cs:line 17",
                "",
                "Failed!  - Failed:     1, Passed:     8, Skipped:     1, Total:    10, Duration: 1 s - NeonFrost.Core.Tests.dll (net7.0)",
                "Passed!  - Failed:     0, Passed:     5, Skipped:     0, Total:     5, Duration: 1 s - NeonFrost.Tools.Tests.dll (net7.0)"
            };
            TestSummary summary = TestOutput.Parse(output);
            Assert.AreEqual((2, 13, 1), (summary.Assemblies, summary.Passed, summary.Skipped));
            Finding failure = summary.Failures.Single();
            Assert.AreEqual(("dotnet/Core.Tests/AddTests.cs", 17), (failure.File, failure.Line));
            Assert.That(failure.Actual, Does.Contain("Expected: 3").And.Contain("But was:  4"));
        }

        [Test]
        public void LoaderBridgeReportsMissingWrongAndWorkingLoaders()
        {
            string folder = AppContext.BaseDirectory;
            LoadOutcome none = ContentLoaderBridge.Load(null, folder);
            Assert.AreEqual((LoadState.NoLoader, "Inhalte: noch kein Lader"), (none.State, none.Message));
            Assert.AreEqual(LoadState.Failed, ContentLoaderBridge.Load(typeof(string), folder).State);
            LoadOutcome loaded = ContentLoaderBridge.Load(typeof(ProbeLoader), folder);
            Assert.AreEqual(LoadState.Loaded, loaded.State);
            Assert.AreEqual("D11", loaded.Problems.Single().Id);
            Assert.That(() => ContentLoaderBridge.Load(typeof(CrashingLoader), folder), Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void FieldListIsMarkdownGroupedByKind()
        {
            var catalog = new FieldCatalog();
            catalog.Register(new FieldInfo("weapons", "damage", "Kommazahl", "0 bis 9", null, "Schaden"));
            catalog.Register(new FieldInfo("enemies", "hp", "ganze Zahl", "1 bis 9", "3", "Leben | Schild"));
            string text = FieldCatalogText.Write(catalog);
            Assert.That(text, Does.Contain("## weapons\n\n| Feld |"));
            Assert.That(text, Does.Contain("| `damage` | Kommazahl | 0 bis 9 | ja | Schaden |"));
            Assert.That(text, Does.Contain("| `hp` | ganze Zahl | 1 bis 9 | nein, sonst 3 | Leben \\| Schild |"));
            Assert.That(text.IndexOf("enemies", StringComparison.Ordinal), Is.LessThan(text.IndexOf("weapons", StringComparison.Ordinal)));
        }

        [Test]
        public void UnknownCommandPrintsHelp()
        {
            var output = new StringWriter();
            Assert.AreEqual(2, CommandList.Run(new[] { "tanzen" }, new ToolContext("", output)));
            Assert.That(output.ToString(), Does.Contain("check").And.Contain("fields"));
        }

        /// <summary>Steht im Test für einen Lader, der ein Problem findet.</summary>
        private static class ProbeLoader
        {
            public static void Load(IContentSource source, ContentReadContext context)
            {
                ContentFile.Open(source, "fehlt.json", "probe", context);
            }
        }

        /// <summary>Steht im Test für einen Lader mit Programmierfehler.</summary>
        private static class CrashingLoader
        {
            public static void Load(IContentSource source, ContentReadContext context)
            {
                throw new NotSupportedException();
            }
        }
    }
}
