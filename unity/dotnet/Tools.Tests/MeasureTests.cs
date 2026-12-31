using System;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Run;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Commands;
using NeonFrost.Tools.Measure;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft die Messbefehle: Rechnung, Vergleichswerte und dass jeder Befehl ein brauchbares Ergebnis druckt.</summary>
    public sealed class MeasureTests
    {
        private static ToolContext Context(TextWriter output)
        {
            return new ToolContext(ToolContext.FindUnityRoot(AppContext.BaseDirectory), output);
        }

        private static string Run(ICommand command, params string[] args)
        {
            var output = new StringWriter();
            Assert.AreEqual(0, command.Run(args, Context(output)), output.ToString());
            return output.ToString();
        }

        [Test]
        public void ASeriesKnowsMeanShareAndMaximum()
        {
            var series = new Series();
            Assert.AreEqual(0f, series.Mean);
            Assert.AreEqual(0f, series.Max);
            for (int i = 1; i <= 10; i++)
            {
                series.Add(i);
            }

            Assert.AreEqual(5.5f, series.Mean, 0.001f);
            Assert.AreEqual(10f, series.At(0.9f));
            Assert.AreEqual(10f, series.Max);
            series.Add(20f);
            Assert.AreEqual(20f, series.Max);
        }

        [Test]
        public void AWarningNeedsAReferenceAndAClearDistance()
        {
            var output = new StringWriter();
            Budgets budgets = Budgets.Load(Context(output));
            Assert.That(budgets, Is.Not.Null, output.ToString());
            Assert.IsFalse(budgets.IsTooHigh(1000f, 0f));
            Assert.IsFalse(budgets.IsTooHigh(10f, 10f));
            Assert.IsTrue(budgets.IsTooHigh(10f * budgets.WarnAboveFactor + 0.1f, 10f));
        }

        [Test]
        public void EveryBuildUsesKnownContent()
        {
            var output = new StringWriter();
            Budgets budgets = Budgets.Load(Context(output));
            ContentDb content = ToolContent.Load(Context(output));
            foreach (string name in new[] { "a", "b", "c" })
            {
                BotBuild build = budgets.BuildOf(name);
                Assert.That(build, Is.Not.Null, name);
                foreach (string gun in build.Guns)
                {
                    Assert.AreEqual(WeaponKind.Gun, content.Weapons[gun].Kind, gun);
                }

                Assert.IsTrue(build.Melee.Length == 0 || content.Weapons[build.Melee].Kind == WeaponKind.Melee, build.Melee);
                foreach (string mod in build.Mods)
                {
                    Assert.IsTrue(content.Mods.Contains(mod), mod);
                }
            }

            Assert.That(budgets.BuildOf("gibtsnicht"), Is.Null);
        }

        [Test]
        public void CalmAndSpeedMeasureAFloor()
        {
            string calm = Run(new CalmCommand(), "--ebene", "1", "--schritte", "600");
            Assert.That(calm, Does.Contain("Kampfsekunden").And.Contain("Gegnerkugeln"));
            string speed = Run(new SpeedCommand(), "--ebene", "1", "--schritte", "600", "--build", "b");
            Assert.That(speed, Does.Contain("üblich").And.Contain("Budget"));
        }

        /// <summary>Es zählen alle Kampfsekunden zusammen, nicht jede Partie gleich viel.</summary>
        [Test]
        public void TheCalmStagePoolsAllSecondsOfAllRuns()
        {
            Budgets budgets = Budgets.Load(Context(new StringWriter()));
            float limit = budgets.FightingOn(5) * budgets.WarnAboveFactor;
            Assert.That(FindingsFor(budgets, Meter(5, limit * 2f), Meter(100, 1f)), Is.Zero, "Fünf Sekunden machen keine Ebene hektisch.");
            Assert.That(FindingsFor(budgets, Meter(5, 1f), Meter(100, limit * 1.2f)), Is.EqualTo(1),
                "Eine kurze ruhige Partie entschuldigt keine lange hektische.");
        }

        [Test]
        public void TheCalmStageAlsoLooksAtThePeaks()
        {
            Budgets budgets = Budgets.Load(Context(new StringWriter()));
            CalmMeter meter = Meter(85, 1f);
            for (int i = 0; i < 15; i++)
            {
                meter.Fighting.Add(20f);
            }

            Assert.That(meter.Fighting.Mean, Is.LessThan(budgets.FightingOn(5) * budgets.WarnAboveFactor));
            Assert.That(FindingsFor(budgets, meter), Is.EqualTo(1), "Im Mittel ruhig, aber jede siebte Sekunde stehen zwanzig da.");
        }

        private static string RowOf(string table) => table.Split('\n').Last(line => line.StartsWith("smg"));

        private static CalmMeter Meter(int seconds, float fighting)
        {
            var meter = new CalmMeter();
            for (int i = 0; i < seconds; i++)
            {
                meter.Bullets.Add(0f);
                meter.Fighting.Add(fighting);
            }

            return meter;
        }

        private static int FindingsFor(Budgets budgets, params CalmMeter[] meters)
        {
            var output = new StringWriter();
            var report = new CheckReport(output);
            report.Begin("Ruhe");
            CalmStage.AddFloor(budgets, 5, meters, report);
            return output.ToString().Split("RUHE").Length - 1;
        }

        [Test]
        public void TtkWithABuildEquipsTheShooter()
        {
            string[] target = { "--ebene", "5", "--waffen", "smg", "--gegner", "guard" };
            string plain = Run(new TtkCommand(), target);
            string equipped = Run(new TtkCommand(), target.Concat(new[] { "--build", "b" }).ToArray());
            Assert.That(equipped, Does.Contain("Ausrüstung b").And.Contain("10 Implantat"));
            Assert.That(RowOf(equipped), Is.Not.EqualTo(RowOf(plain)));
            var output = new StringWriter();
            Assert.AreEqual(2, new TtkCommand().Run(new[] { "--build", "gibtsnicht" }, Context(output)));
        }

        [Test]
        public void TtkPrintsOneRowPerWeapon()
        {
            string table = Run(new TtkCommand(), "--waffen", "smg,bat", "--gegner", "thug");
            Assert.That(table, Does.Contain("smg").And.Contain("bat").And.Contain("thug"));
            var output = new StringWriter();
            Assert.AreEqual(2, new TtkCommand().Run(new[] { "--waffen", "gibtsnicht" }, Context(output)));
            Assert.That(output.ToString(), Does.Contain("gibtsnicht"));
        }
    }
}
