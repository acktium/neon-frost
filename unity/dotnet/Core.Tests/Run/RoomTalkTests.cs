using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, was die Brüder zu Räumen sagen, und den stillen Moment am Feuerfass.</summary>
    public sealed class RoomTalkTests
    {
        private static CityTuning Tuning => TestContent.Db.Tuning.City;

        [Test]
        public void TheBrothersCommentARoomOnceAndTheOtherAnswers()
        {
            TestWorld world = Office(false);
            world.Step((int)((Tuning.Rooms.FirstSeconds - 1f) * Sim.TickRate));
            Assert.That(LinesOf(world), Is.Empty);
            world.Step(8 * Sim.TickRate);
            SimEvent[] lines = LinesOf(world);
            Assert.That(lines.Select(line => line.Key), Is.EqualTo(new[] { "rooms.office", "rooms.office_answer" }));
            Assert.That(lines[0].SourceId, Is.EqualTo(world.Big.Id));
            Assert.That(lines[1].SourceId, Is.EqualTo(world.Small.Id));
            Assert.That(lines[1].Amount, Is.EqualTo(lines[0].Amount), "Die Antwort passt zur ersten Zeile.");
            world.Step((int)((Tuning.Rooms.PauseSeconds + 5f) * Sim.TickRate));
            Assert.That(LinesOf(world), Has.Length.EqualTo(2), "Je Raumart und Ebene nur einmal.");
        }

        [Test]
        public void AloneThereIsNoAnswer()
        {
            TestWorld world = Office(true);
            world.Step(20 * Sim.TickRate);
            Assert.That(LinesOf(world).Select(line => line.Key), Is.EqualTo(new[] { "rooms.office" }));
        }

        [Test]
        public void NobodyChatsDuringAnAlarm()
        {
            TestWorld world = Office(false);
            for (int i = 0; i < 20 * Sim.TickRate; i++)
            {
                world.Floor.Alarm.Left = 5f;
                world.Step();
            }

            Assert.That(LinesOf(world), Is.Empty);
        }

        [Test]
        public void EveryLineBelongsToARoomAndHasAnAnswerForEachVersion()
        {
            string[] spoken = TestContent.Real.Levels.All.SelectMany(level => level.Rooms).Select(RoomTalk.KeyOf)
                .Where(key => key.Length > 0).Distinct().ToArray();
            string[] written = TestContent.Real.Texts.Keys.Where(key => key.StartsWith("rooms.", System.StringComparison.Ordinal)
                && !key.EndsWith("_answer", System.StringComparison.Ordinal)).ToArray();
            Assert.That(spoken, Is.SubsetOf(written));
            foreach (string key in written)
            {
                string answer = key.Replace("_mild", "") + "_answer";
                Assert.That(TestContent.Real.Texts.All(answer).Count, Is.EqualTo(TestContent.Real.Texts.All(key).Count), key);
            }
        }

        [Test]
        public void WarmingUpTogetherHealsOncePerPlace()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddProp(world, "fire_barrel", world.Big.Pos + new Vec2(60f, 40f));
            world.Step((int)(Tuning.Quiet.Seconds + 1f) * Sim.TickRate);
            Assert.That(world.Floor.City.WarmedList, Is.Empty, "Sind beide gesund, bleibt der Ort für später.");
            HealService.Initialize(world.Big, 20f, world.Big.MaxHealth);
            HealService.Initialize(world.Small, 20f, world.Small.MaxHealth);
            world.Big.SecondsSinceHurt = world.Small.SecondsSinceHurt = 100f;
            world.Step((int)(Tuning.Quiet.Seconds * Sim.TickRate) - 5);
            Assert.That(world.Big.Health, Is.EqualTo(20f));
            world.Step(10);
            float healed = 20f + world.Big.MaxHealth * Tuning.Quiet.HealthFraction;
            Assert.That(world.Big.Health, Is.EqualTo(healed).Within(0.01f));
            Assert.That(world.Small.Health, Is.GreaterThan(20f));
            world.Step((int)(Tuning.Quiet.Seconds * 2f * Sim.TickRate));
            Assert.That(world.Big.Health, Is.EqualTo(healed).Within(0.01f));
        }

        [Test]
        public void OneBrotherAloneAtTheFireIsNotEnough()
        {
            TestWorld world = RunWorlds.Room();
            RunWorlds.AddProp(world, "fire_barrel", world.Big.Pos + new Vec2(60f, 0f));
            MotionService.Teleport(world.Small, world.Spot('2'));
            HealService.Initialize(world.Big, 20f, world.Big.MaxHealth);
            world.Step((int)(Tuning.Quiet.Seconds * 2f * Sim.TickRate));
            Assert.That(world.Big.Health, Is.EqualTo(20f));
        }

        private static SimEvent[] LinesOf(TestWorld world)
        {
            return world.Events.Where(e => e.Kind == SimEventKind.Bark && e.Key.StartsWith("rooms.", System.StringComparison.Ordinal))
                .ToArray();
        }

        private static TestWorld Office(bool isSolo)
        {
            return new TestWorld(new TestMap("##########", "#........#", "#.A......#", isSolo ? "#........#" : "#.B......#", "#........#",
                "##########") { RestrictedTiles = "1, 1, 8, 4" });
        }
    }
}
