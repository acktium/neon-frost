using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, was man von Gangs und Streifenwagen sieht und liest.</summary>
    public sealed class GangViewTests
    {
        [Test]
        public void EveryGangNoticeNamesTheGangAndLeavesNoGap()
        {
            GameSession session = Start();
            FloorContext c = session.Context;
            var texts = new UiTexts(TestContent.Real);
            GangWar.TryStart(c, c.Floor.Stations.Incident);
            foreach (string key in new[]
            {
                "run.gang_hint", "run.gang_warn", "run.gang_attack", "run.gang_betrayed", "run.gang_wiped", "run.gang_toll", "run.gang_job",
                "run.war", "run.war_won", "run.war_lost"
            })
            {
                var notice = new SimEvent(SimEventKind.Notice, 0, 1, amount: 2f, amount2: 3f, key: key);
                string shown = GangTexts.Fill(texts.Get(key), notice, c.Floor, texts);
                Assert.That(shown, Does.Not.Contain("{").And.Not.Contain("["), key);
                Assert.That(shown, Does.Contain(c.Floor.Gangs.Corners[0].Name), key);
            }
        }

        [Test]
        public void WarningShowsTheBorderAndACarIsDrawnWithItsLights()
        {
            GameSession session = Start();
            FloorState floor = session.Floor;
            var sprites = new SpriteCatalog();
            var builder = new PlanBuilder(TestContent.Real, sprites);
            GangCorner corner = floor.Gangs.Corners[0];
            int calm = Draw(builder, floor, corner.Center).Sprites.Count;
            corner.Mood = GangMood.Warning;
            Assert.That(Draw(builder, floor, corner.Center).Sprites.Count, Is.GreaterThan(calm + 20));

            Assert.That(Traffic.TryStartPatrol(session.Context, floor.Stations.Incident), Is.True);
            Vehicle car = floor.Traffic.Vehicles[0];
            car.Along = car.PrevAlong = (car.Lane.Start + car.Lane.End) / 2f;
            ViewPlan view = Draw(builder, floor, car.Position);
            Assert.That(view.Sprites.Count(draw => draw.Sprite.Key == "props/vehicle_police"), Is.EqualTo(1));
            Assert.That(view.Lights.Any(light => Vec2.Distance(light.Position, car.Position) < 20f), Is.True);
            Assert.That(sprites.Missing, Is.Empty);
        }

        private static ViewPlan Draw(PlanBuilder builder, FloorState floor, Vec2 center)
        {
            var plan = new FramePlan();
            plan.Clear();
            plan.View(0).Center = center;
            builder.Build(plan, floor, 1f);
            return plan.View(0);
        }

        private static GameSession Start()
        {
            return GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner", startFloor: 3));
        }
    }
}
