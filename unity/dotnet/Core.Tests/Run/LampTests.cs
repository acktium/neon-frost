using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Lichtschalter, zerschossene Lampen, die Dunkelheit danach und wer nachsehen kommt.</summary>
    public sealed class LampTests
    {
        private static readonly LampTuning Tuning = TestContent.Db.Tuning.Lamps;

        [TestCase("streetlamp")]
        [TestCase("neon_sign")]
        public void HoldingSwitchesOffAndANewPressSwitchesOn(string id)
        {
            TestWorld world = RunWorlds.Room();
            Prop lamp = HideoutTests.Beside(world, id);
            InteractionList.TryFind(world.Context, world.Big, out InteractionTarget target);
            Assert.That(target.TextKey, Is.EqualTo("stations.lamp_off"));
            world.Step(60, RunWorlds.HoldUse);
            Assert.That(lamp.State.IsLit, Is.True);
            world.Step(180, RunWorlds.HoldUse);
            Assert.That(lamp.State.IsLit, Is.False, "Weiter halten schaltet nicht zurück.");
            Assert.That(lamp.State.TraceLeft, Is.GreaterThan(0f));
            world.Step(1);
            world.Step(80, RunWorlds.HoldUse);
            Assert.That(lamp.State.IsLit, Is.True);
            Assert.That(lamp.State.TraceLeft, Is.Zero);
        }

        [Test]
        public void ABrokenLampIsHeardAndStaysDark()
        {
            TestWorld world = RunWorlds.Room();
            Prop lamp = HideoutTests.Beside(world, "streetlamp");
            Npc foe = RunWorlds.AddNpc(world, TestContent.Brawler, lamp.Pos + new Vec2(200f, 0f));
            foe.Facing = Vec2.Right;
            PropDamageService.Damage(world.Context, lamp, HitRequest.Overkill, world.Big.Id, SourceSide.Brother);
            Noise noise = world.Floor.Noises.Single(heard => heard.IsLoud);
            Assert.That(noise.RadiusPx, Is.EqualTo(Tuning.BreakNoiseRadiusPx));
            Assert.That(noise.Cause, Is.EqualTo(NoiseCause.Other), "Glas ruft keine Verstärkung.");
            world.Step();
            Assert.That(foe.Brain.Mood, Is.EqualTo(NpcMood.Search));
            Assert.That(LampService.IsShining(lamp), Is.False);
            Assert.That(InteractionList.TryFind(world.Context, world.Big, out _), Is.False);
        }

        [Test]
        public void DarknessShortensSightAndSlowsDetection()
        {
            FloorContext c = AtALonelyLamp(out Player big, out Prop lamp);
            LampService.Step(c);
            Assert.That(big.Motion.Darkness, Is.Zero, "Solange nichts gelöscht ist, gilt die alte Abstimmung.");
            lamp.State.IsLit = false;
            LampService.Step(c);
            Assert.That(big.Motion.Darkness, Is.EqualTo(1f).Within(0.001f));
            Assert.That(LampService.SightFactor(c, big), Is.EqualTo(Tuning.DarkSightFactor).Within(0.001f));
            Assert.That(LampService.DetectFactor(c, big), Is.EqualTo(Tuning.DarkDetectFactor).Within(0.001f));

            Npc guard = Spawner.Spawn(c, "guard", new NpcOrigin(big.Pos + new Vec2(100f, 0f)));
            guard.Facing = -Vec2.Right;
            float dark = PerceptionSight.DetectSeconds(c, guard, big);
            lamp.State.IsLit = true;
            LampService.Step(c);
            Assert.That(dark, Is.EqualTo(PerceptionSight.DetectSeconds(c, guard, big) * Tuning.DarkDetectFactor).Within(0.01f));
        }

        [Test]
        public void EmpDarkensToButLeavesNoTraceAndFireBrightens()
        {
            FloorContext c = AtALonelyLamp(out Player big, out Prop lamp);
            lamp.State.OffLeft = 5f;
            LampService.Step(c);
            Assert.That(big.Motion.Darkness, Is.GreaterThan(0.9f));
            Assert.That(lamp.State.TraceLeft, Is.Zero);
            ZoneService.StartFire(c, big.Pos, 60f, 5f, 0, SourceSide.World);
            c.Floor.ZoneList.AddRange(c.Floor.NewZones);
            c.Floor.NewZones.Clear();
            LampService.Step(c);
            Assert.That(big.Motion.Darkness, Is.Zero);
        }

        [Test]
        public void OneGuardLooksAndSwitchesItOnAgain()
        {
            TestWorld world = GuardedLamp(out Prop lamp, out Npc guard, out Npc other);
            LampService.Toggle(world.Context, world.Big, lamp);
            Assert.That(world.Big.Ability.IsCloaked, Is.False, "Der Griff zum Schalter verrät einen Getarnten.");
            world.Big.Ability.CloakLeft = 1000f;
            Assert.That(world.StepUntil(() => lamp.State.TraceFinderId != 0, 4f), Is.True);
            Assert.That(new[] { guard.Id, other.Id }, Does.Contain(lamp.State.TraceFinderId));
            Assert.That(guard.Brain.Mood == NpcMood.Search ^ other.Brain.Mood == NpcMood.Search, Is.True, "Nur einer geht.");
            Assert.That(world.StepUntil(() => lamp.State.IsLit, 8f), Is.True);
            Assert.That(lamp.State.TraceLeft, Is.Zero);
        }

        [Test]
        public void NobodyRepairsABrokenLamp()
        {
            TestWorld world = GuardedLamp(out Prop lamp, out _, out _);
            PropDamageService.Damage(world.Context, lamp, HitRequest.Overkill, world.Big.Id, SourceSide.Brother);
            world.Step(12 * Sim.TickRate);
            Assert.That(lamp.State.IsLit, Is.False);
        }

        // Kai ist getarnt und weit weg; die Wachen sind feindlich, weil streunende Gangs ab dieser Ebene immer angreifen.
        private static TestWorld GuardedLamp(out Prop lamp, out Npc guard, out Npc other)
        {
            TestWorld world = RunWorlds.Room(TestContent.Db.Tuning.Alarm.GangHostileFromFloor);
            world.Big.Ability.CloakLeft = 1000f;
            world.Small.Ability.CloakLeft = 1000f;
            lamp = RunWorlds.AddProp(world, "streetlamp", world.Spot('2') + new Vec2(-200f, 0f));
            guard = Watcher(world, lamp, new Vec2(150f, 0f));
            other = Watcher(world, lamp, new Vec2(150f, 60f));
            return world;
        }

        private static Npc Watcher(TestWorld world, Prop lamp, Vec2 offset)
        {
            Npc npc = RunWorlds.AddNpc(world, "thug", lamp.Pos + offset);
            npc.Facing = -offset.Normalized;
            return npc;
        }

        /// <summary>Stellt Kai auf einer echten Karte unter eine Laterne, die kein anderes Licht erreicht.</summary>
        private static FloorContext AtALonelyLamp(out Player big, out Prop lamp)
        {
            foreach (LevelDef level in TestContent.Real.Levels.All)
            {
                foreach (LevelLight light in level.Lights)
                {
                    bool isAlone = level.Lights.Count(other => Vec2.Distance(other.Position, light.Position) < other.RadiusPx) == 1;
                    if (!isAlone || level.Props.All(prop => prop.Id != light.Prop || prop.Kind != "streetlamp"))
                    {
                        continue;
                    }

                    FloorContext c = RealFloor.Of(level);
                    big = c.Floor.PlayerOf(BrotherId.Big);
                    lamp = c.Floor.FindProp(light.Prop);
                    MotionService.Teleport(big, light.Position + new Vec2(0f, 20f));
                    return c;
                }
            }

            throw new AssertionException("Keine Karte hat eine einzeln stehende Laterne.");
        }
    }
}
