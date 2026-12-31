using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Enemies;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Integration
{
    /// <summary>Prüft das Zusammenspiel aller Pakete: Der Bot kämpft auf echten Karten, und die Grundregeln halten dabei.</summary>
    public sealed class BotFloorTests
    {
        private const int FightSteps = 60 * Sim.TickRate;

        // Mehr als Rundung: So tief darf niemand auch nur einen Schritt lang in einer Wand stehen.
        private const float MaxDepthPx = 0.5f;

        [Test]
        public void TheBotPlaysTheFirstFloorFromTheStartToTheElevator()
        {
            var bot = new BotRun(TestContent.Real, BotFights.Setup(1, 1));
            BotFloorResult result = bot.PlayFloor(BotFights.MaxFloorSteps);
            Assert.That(result.Outcome, Is.EqualTo(BotOutcome.Done), result.Level + ": " + result.Reason);
            Assert.That(bot.Session.Phase, Is.EqualTo(SessionPhase.Rest));
        }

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
        public void NobodyStandsInAWallAndEveryFightStaysCalm(int floor)
        {
            int shots = 0;
            BotFights.Play(floor, 1, FightSteps, session =>
            {
                if (session.Phase != SessionPhase.Floor)
                {
                    return;
                }

                CalmCheck.All(session.Context);
                CheckPlaces(session.Context);
                shots += session.Context.Events.Count(happened => happened.Kind == SimEventKind.Shot);
            });
            Assert.That(shots, Is.GreaterThan(0), "Ohne einen Schuss hat der Test keinen Kampf gesehen.");
        }

        private static void CheckPlaces(FloorContext c)
        {
            foreach (Actor actor in c.Floor.Players.Cast<Actor>().Concat(c.Floor.Npcs))
            {
                bool isFlying = actor is Npc npc && npc.IsFlying;
                float radius = MotionService.CollisionRadius(c.Tuning, actor);
                Assert.That(Collision.Depth(c.Floor, actor.Pos, radius, isFlying), Is.LessThanOrEqualTo(MaxDepthPx),
                    ((actor as Npc)?.Kind ?? "Bruder") + " steckt in Schritt " + c.Floor.Tick + " fest bei " + actor.Pos);
            }
        }
    }
}
