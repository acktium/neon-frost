using System;
using System.IO;
using System.Linq;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Commands;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft Zeitlimit, Folgefehler und das Urteil über den Bot: Jede Meldung nennt den wahren Grund.</summary>
    public sealed class TimeLimitTests
    {
        private static string Report(Action<CheckReport> fill)
        {
            var output = new StringWriter();
            var report = new CheckReport(output);
            report.Begin("Probe");
            fill(report);
            report.End(0.1d);
            report.Finish();
            return output.ToString();
        }

        [TestCase(null, TimeLimit.DefaultMinutes)]
        [TestCase("", TimeLimit.DefaultMinutes)]
        [TestCase("viel", TimeLimit.DefaultMinutes)]
        [TestCase("0", TimeLimit.DefaultMinutes)]
        [TestCase("-5", TimeLimit.DefaultMinutes)]
        [TestCase("9999", TimeLimit.DefaultMinutes)]
        [TestCase("45", 45)]
        public void TheLimitComesFromTheVariableIfItMakesSense(string text, int expected)
        {
            Assert.AreEqual(expected, TimeLimit.Read(text));
        }

        [Test]
        public void AnExceededLimitSaysThatTheProjectIsNotToBlame()
        {
            Finding finding = TimeLimit.Exceeded("Tests", 20, "dotnet test dotnet/Core.Tests");
            Assert.AreEqual(TimeLimit.FindingId, finding.Id);
            Assert.IsFalse(finding.IsWarning);
            Assert.That(finding.Actual, Does.Contain("20 Minuten").And.Contain("ausgelastet"));
            Assert.That(finding.Remedy, Does.Contain(TimeLimit.Variable).And.Contain("dotnet test dotnet/Core.Tests"));
            Assert.That(TimeLimit.Help, Does.Contain(TimeLimit.Variable));
        }

        [Test]
        public void AProgramOverTheLimitIsStoppedAndSaysSo()
        {
            // Null Minuten sind sofort vorbei; dotnet selbst braucht länger.
            ProcessResult result = ProcessRunner.RunLimited(Path.GetTempPath(), 0, "--version");
            Assert.IsTrue(result.IsTimedOut);
        }

        [Test]
        public void TestFailuresAfterBrokenContentsAreOneFinding()
        {
            Finding[] failures = Enumerable.Range(1, 7).Select(i => new Finding("TEST", "Fall " + i, "dotnet", 0, "x", "y")).ToArray();
            var summary = new TestSummary(3, 100, 0, failures);
            string good = Report(report => TestStage.AddFailures(summary, false, report));
            Assert.That(good, Does.Contain("FEHLER (7) - zuerst: TEST"));
            string broken = Report(report => TestStage.AddFailures(summary, true, report));
            Assert.That(broken, Does.Contain("FEHLER (1) - zuerst: FOLGE"));
            Assert.That(broken, Does.Contain("7 Tests gescheitert").And.Contain("Fall 1").And.Not.Contain("Fall 7"));
        }

        [Test]
        public void ADeadBotIsAHintAndAStuckOneAnError()
        {
            const string dead = "Ebene 6 (e06_v01): tot nach Schritt 900 (15 s), besiegt 1, am Boden 2, bei x 1 y 2, offen: Boss (0 von 1)";
            const string stuck = "Ebene 3 (e03_v01): festgesteckt nach Schritt 900 (15 s), besiegt 1, am Boden 0, offen: Hacken";
            string hint = Report(report => BotStage.Judge(new ProcessResult(0, new[] { dead }), 20, report));
            Assert.That(hint, Does.Contain("tot nach Schritt").And.Not.Contain("FEHLER"));
            string error = Report(report => BotStage.Judge(new ProcessResult(BotCommand.StuckExitCode, new[] { dead, stuck }), 20, report));
            Assert.That(error, Does.Contain("FEHLER (1) - zuerst: BOT").And.Contain("festgesteckt").And.Not.Contain("stürzt ab"));
            string crash = Report(report => BotStage.Judge(new ProcessResult(134, new[] { "kaputt" }), 20, report));
            Assert.That(crash, Does.Contain("stürzt ab").And.Contain("kaputt"));
            string late = Report(report => BotStage.Judge(new ProcessResult(-1, new[] { dead }, true), 20, report));
            Assert.That(late, Does.Contain("zuerst: " + TimeLimit.FindingId).And.Not.Contain("stürzt ab"));
        }

        [Test]
        public void SeveralSeedsAreRead()
        {
            Assert.IsTrue(BotOptions.TryRead(new[] { "--seed", "3,5", "--build", "b" }, out BotOptions options, out string _));
            Assert.That(options.Seeds, Is.EqualTo(new[] { 3UL, 5UL }));
            Assert.AreEqual("b", options.Build);
            Assert.IsFalse(BotOptions.TryRead(new[] { "--seed", "3,x" }, out options, out string problem));
            Assert.That(problem, Does.Contain("3,x"));
        }
    }
}
