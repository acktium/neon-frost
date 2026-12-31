using System.Diagnostics;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Lässt echte Ebenen mit allen ihren Figuren laufen: Nichts wirft, und die Ruhegrenzen halten auch dort.</summary>
    public sealed class RealLevelTests
    {
        private const int Steps = 40 * Sim.TickRate;

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        public void ARealFloorStaysCalmWhileTheBrothersWander(int floor)
        {
            var driver = new SimDriver(TestContent.Real, new RunSetup((ulong)floor, "runner", "ghost", startFloor: floor), 7);
            var watch = Stopwatch.StartNew();
            int windups = 0;
            driver.Run(Steps, session =>
            {
                if (session.Phase != SessionPhase.Floor)
                {
                    return;
                }

                foreach (Player player in session.Floor.Players)
                {
                    HealService.Heal(session.Context, player, player.MaxHealth);
                }

                CalmCheck.All(session.Context);
                windups += session.Context.Events.Count(happened => happened.Kind == SimEventKind.WindupStarted);
            });
            TestContext.Out.WriteLine("Ebene " + floor + ": " + windups + " Ansagen, " + watch.Elapsed.TotalMilliseconds / Steps
                + " ms je Schritt, Sterne " + driver.Session.Run.Wanted.Stars + ", Alarme " + driver.Session.Floor.Alarm.Count);
            Assert.That(driver.Session.Floor.Tick, Is.GreaterThan(0));
        }
    }
}
