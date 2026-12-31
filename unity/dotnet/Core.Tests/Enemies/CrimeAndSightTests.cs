using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Classes;
using NeonFrost.Core.Tests.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft, was eine Tat wert ist, wer sie sieht und wen der Schild-Zusatz schützt.</summary>
    public sealed class CrimeAndSightTests
    {
        private static WantedTuning Wanted => TestContent.Db.Tuning.Wanted;

        [Test]
        public void ARobbedCashMachineIsATheftAndAHackedOneIsNot()
        {
            TestWorld robbed = RunWorlds.Room();
            RunWorlds.AddProp(robbed, "atm", robbed.Spot('1'));
            RunWorlds.AddNpc(robbed, "civilian", robbed.Spot('1') + new Vec2(0f, 90f));
            var hold = new PlayerCommand(Vec2.Zero, Vec2.Zero, false, Buttons.Interact, Buttons.None);
            robbed.Step(1, Inputs.Press(Buttons.Interact));
            Assert.That(robbed.StepUntil(() => robbed.CountEvents(SimEventKind.Crime) > 0, 6f, hold), Is.True);
            Assert.That(robbed.Events.Single(happened => happened.Kind == SimEventKind.Crime).Key, Is.EqualTo(AlarmCrimes.Theft));
            Assert.That(robbed.Context.Run.Wanted.Heat, Is.EqualTo(Wanted.TheftHeat).Within(0.01f));

            TestWorld hacked = GearWorld.Of("hacker", "############", "#..........#", "#A.........#", "#..........#", "############");
            Prop machine = GearWorld.AddProp(hacked, "atm", hacked.Big.Pos + Vec2.Right * 200f);
            GearWorld.AddNpc(hacked, "civilian", hacked.Big.Pos + new Vec2(200f, 48f));
            hacked.Step(1, GearWorld.Ability(machine.Pos));
            hacked.Step(10);
            Assert.That(machine.State.IsUsed, Is.True);
            Assert.That(hacked.CountEvents(SimEventKind.Crime), Is.Zero);
            Assert.That(hacked.Context.Run.Wanted.Heat, Is.Zero);
        }

        [Test]
        public void AnUnseenDeathIsARumourUnlessItWasAPoliceman()
        {
            Assert.That(HeatOfKilling("cop"), Is.EqualTo(Wanted.KillHeat + Wanted.PoliceKillExtraHeat).Within(0.001f));
            Assert.That(HeatOfKilling("civilian"), Is.EqualTo(Wanted.KillHeat * Wanted.UnseenFactor).Within(0.001f));
        }

        [Test]
        public void OnlyWatchfulEyesSeeBesideThem()
        {
            var arena = new EnemyArena(1, isCoop: false);
            StealthTuning stealth = arena.World.Context.Tuning.Stealth;
            Npc guard = arena.Spawn("guard", new Vec2(200f, 0f));
            Npc psycho = arena.Spawn("thug", new Vec2(200f, 0f), SpawnRole.Psycho);
            float between = (stealth.SightHalfAngleDegrees + stealth.AlertSightHalfAngleDegrees) * 0.5f * MathUtil.Pi / 180f;
            float toBrother = (arena.Big.Pos - guard.Pos).Angle;
            guard.Facing = Vec2.FromAngle(toBrother + between);
            psycho.Facing = guard.Facing;
            guard.Brain.IsAlerted = false;
            guard.Brain.IsProvoked = false;
            guard.Brain.Mood = NpcMood.Calm;
            psycho.Brain.Mood = NpcMood.Calm;
            psycho.Brain.IsProvoked = false;
            FloorContext c = arena.World.Context;
            Assert.That(PerceptionSight.CanSee(c, guard, arena.Big), Is.False, "ruhige Wache");
            Assert.That(PerceptionSight.CanSee(c, psycho, arena.Big), Is.True, "Cyberpsycho");
            guard.Brain.IsProvoked = true;
            Assert.That(PerceptionSight.CanSee(c, guard, arena.Big), Is.True, "gereizte Wache");
        }

        [TestCase(SpawnRole.None)]
        [TestCase(SpawnRole.Psycho)]
        [TestCase(SpawnRole.Target)]
        public void TheShieldTraitSurvivesEveryRole(SpawnRole role)
        {
            var arena = new EnemyArena(3);
            Npc npc = Spawner.Spawn(arena.World.Context, "thug", new NpcOrigin(arena.Big.Pos + new Vec2(200f, 0f), role),
                new[] { "schild" });
            Assert.That(npc.MaxShield, Is.GreaterThan(0f));
            Assert.That(npc.Shield, Is.EqualTo(npc.MaxShield));
        }

        private static float HeatOfKilling(string kind)
        {
            TestWorld world = RunWorlds.Room();
            Npc victim = RunWorlds.AddNpc(world, kind, world.Spot('2'));
            // Der Tote ist kein Zeuge seines eigenen Todes.
            victim.Health = 0f;
            AlarmCrimes.NoteKill(world.Context, world.Big, victim);
            return world.Context.Run.Wanted.Heat;
        }
    }
}
