using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Prüft auf allen echten Karten mit wilden Eingaben: keine Ausnahme, keine ungültige Zahl, niemand in der Wand.</summary>
    [Parallelizable(ParallelScope.All)]
    public sealed class RFuzzTests
    {
        // Mehr Startzahlen für eine gründliche Suche: Umgebungsvariable NF_R_SEEDS setzen.
        private static readonly int Seeds = int.TryParse(Environment.GetEnvironmentVariable("NF_R_SEEDS"), out int seeds) ? seeds : 1;

        // Der tägliche Lauf bleibt kurz, die gründliche Suche spielt je Karte eine halbe Minute.
        private static readonly int Steps = Seeds > 1 ? 1800 : 600;

        public static IEnumerable<string> Levels => TestContent.Real.Levels.Ids.OrderBy(id => id, StringComparer.Ordinal);

        [TestCaseSource(nameof(Levels))]
        public void WildInputBreaksNothingOnAnyMap(string level)
        {
            var problems = new Dictionary<string, string>();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                Play(level, (ulong)seed, problems);
            }

            Assert.That(problems.Values, Is.Empty, string.Join("\n", problems.Values));
        }

        [TestCase("e02_v03", 1UL)]
        [TestCase("e06_v02", 2UL)]
        [TestCase("e09_v04", 3UL)]
        [TestCase("e10_v02", 4UL)]
        public void TheSameWildInputLeadsToTheSameState(string level, ulong seed)
        {
            var first = new RChaos(level, seed);
            var second = new RChaos(level, seed);
            for (int step = 1; step <= 1500 && first.Session.Phase == SessionPhase.Floor; step++)
            {
                first.Step();
                second.Step();
                if (step % 100 == 0 && first.Session.Phase == SessionPhase.Floor)
                {
                    Assert.That(StateHash.Of(second.Session.Run, second.Session.Floor),
                        Is.EqualTo(StateHash.Of(first.Session.Run, first.Session.Floor)), level + " Schritt " + step);
                }
            }
        }

        private static void Play(string level, ulong seed, Dictionary<string, string> problems)
        {
            var chaos = new RChaos(level, seed, isSolo: seed % 5 == 0);
            var invariants = new RInvariants();
            for (int step = 1; step <= Steps && chaos.Session.Phase == SessionPhase.Floor; step++)
            {
                try
                {
                    chaos.Step();
                }
                catch (Exception broken) when (!(broken is AssertionException))
                {
                    string at = broken.StackTrace.Split('\n')[0].Trim();
                    problems[at] = level + " Startzahl " + seed + " Schritt " + step + ": " + broken.Message + " " + broken.StackTrace;
                    return;
                }

                foreach (string problem in invariants.Find(chaos.Session.Context))
                {
                    // Gleichartiges nur einmal: ohne Zahlen verglichen.
                    string kind = new string(problem.Where(sign => !char.IsDigit(sign) && sign != '.' && sign != '-').ToArray());
                    if (!problems.ContainsKey(kind))
                    {
                        problems[kind] = level + " Startzahl " + seed + " Schritt " + step + ": " + problem;
                    }
                }
            }
        }
    }
}
