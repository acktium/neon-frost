using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Integration
{
    /// <summary>Prüft: gleiche Startzahl, gleiche Eingaben, gleicher Lauf, auch mitten in echten Kämpfen des Bots.</summary>
    public sealed class DeterminismTests
    {
        private const int Steps = 3600;
        private const int HashEvery = 120;

        [TestCase(1)]
        [TestCase(7)]
        public void TwoBotRunsWithTheSameSeedStayEqualStepByStep(int floor)
        {
            List<ulong> first = Hashes(floor, 3);
            Assert.That(first, Has.Count.GreaterThan(5));
            Assert.That(Hashes(floor, 3), Is.EqualTo(first));
        }

        [Test]
        public void AnotherSeedPlaysDifferently()
        {
            Assert.That(Hashes(1, 4), Is.Not.EqualTo(Hashes(1, 3)));
        }

        private static List<ulong> Hashes(int floor, ulong seed)
        {
            var hashes = new List<ulong>();
            int steps = 0;
            BotFights.Play(floor, seed, Steps, session =>
            {
                steps++;
                if (steps % HashEvery == 0 && session.Phase == SessionPhase.Floor)
                {
                    hashes.Add(StateHash.Of(session.Run, session.Floor));
                }
            });
            return hashes;
        }
    }
}
