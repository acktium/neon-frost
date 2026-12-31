using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Prüft den Fernhack an jeder hackbaren Art, seine Zielwahl und den Speicher.</summary>
    public sealed class HackTests
    {
        private const string Hacker = "hacker";

        private static readonly string[] Hall = { "############", "#..........#", "#A.........#", "#..........#", "############" };

        [TestCase("turret", HackTargetKind.Turret, "turret", 1)]
        [TestCase("camera", HackTargetKind.Camera, "camera", 0)]
        [TestCase("safe", HackTargetKind.Safe, "safe", 0)]
        [TestCase("terminal", HackTargetKind.Terminal, "terminal", 0)]
        [TestCase("atm", HackTargetKind.Atm, "atm", 0)]
        [TestCase("vending", HackTargetKind.Vending, "vending", 0)]
        [TestCase("generator", HackTargetKind.Generator, "generator", 0)]
        [TestCase("mainframe", HackTargetKind.Mainframe, "mainframe", 1)]
        public void EveryDeviceIsMarkedPaidAndHackedOnce(string kind, HackTargetKind expected, string costField, int surcharges)
        {
            float cost = GearWorld.AbilityValue(Hacker, "memoryCosts." + costField)
                + surcharges * GearWorld.AbilityValue(Hacker, "memoryCosts.surcharge");
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop prop = GearWorld.AddProp(world, kind, world.Big.Pos + Vec2.Right * 200f);
            world.Step(1, Inputs.AimAt(prop.Pos));
            AbilityState state = world.Big.Ability;
            Assert.That(state.HackKind, Is.EqualTo(expected));
            Assert.That(state.HackTargetId, Is.EqualTo(prop.Id));
            Assert.That(state.HackCost, Is.EqualTo(cost));

            world.Step(1, GearWorld.Ability(prop.Pos));
            Assert.That(state.Memory, Is.EqualTo(state.MemoryMax - cost).Within(0.05f));
            Assert.That(state.CooldownLeft, Is.GreaterThan(0f));
            world.Step(1, Inputs.AimAt(prop.Pos));
            Assert.That(state.HackKind, Is.EqualTo(HackTargetKind.None), "Dasselbe Ding darf nicht noch einmal zählen.");
        }

        [Test]
        public void TurretFightsForTheBrothersAndCameraGoesDark()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop turret = GearWorld.AddProp(world, "turret", world.Big.Pos + Vec2.Right * 200f);
            world.Step(1, GearWorld.Ability(turret.Pos));
            Assert.That(turret.State.AllyLeft, Is.EqualTo(GearWorld.AbilityValue(Hacker, "devices.turretAllySeconds")).Within(0.05f));

            world = GearWorld.Of(Hacker, Hall);
            Prop camera = GearWorld.AddProp(world, "camera", world.Big.Pos + Vec2.Right * 200f);
            world.Step(1, GearWorld.Ability(camera.Pos));
            Assert.That(camera.State.OffLeft, Is.EqualTo(float.PositiveInfinity));
        }

        [TestCase("safe")]
        [TestCase("terminal")]
        [TestCase("atm")]
        [TestCase("vending")]
        public void MachinesGiveSomethingReachable(string kind)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop prop = GearWorld.AddProp(world, kind, world.Big.Pos + Vec2.Right * 200f);
            world.Step(1, GearWorld.Ability(prop.Pos));
            Assert.That(world.Floor.PickupList.Count, Is.EqualTo(1));
            Pickup pickup = world.Floor.PickupList[0];
            Assert.That(Collision.IsFree(world.Floor, pickup.Pos, 6f), Is.True);
            Assert.That(pickup.Item == PickupKeys.Credits, Is.EqualTo(kind != "vending"));
            Assert.That(prop.State.IsUsed, Is.True);
            Assert.That(world.CountEvents(SimEventKind.PropUsed), Is.EqualTo(1));
        }

        [Test]
        public void LockedDoorOpensAndTheHackerStaysOutside()
        {
            TestWorld world = GearWorld.Of(Hacker, "############", "#A...L.....#", "############");
            Door door = world.Floor.DoorList[0];
            Vec2 center = world.Context.Map.CenterOf(door.TileX, door.TileY);
            world.Step(1, GearWorld.Ability(center));
            Assert.That(door.State.IsLocked, Is.False);
            Assert.That(world.Context.Map.At(door.TileX, door.TileY).Id, Is.Not.EqualTo(TileKeys.LockedDoor));
            Assert.That(world.CountEvents(SimEventKind.Unlocked), Is.EqualTo(1));
        }

        [Test]
        public void RobotChangesSides()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Npc robot = GearWorld.AddNpc(world, "elfbot", world.Big.Pos + Vec2.Right * 200f);
            world.MakeFight(robot, world.Big);
            world.Step(1, GearWorld.Ability(robot.Pos));
            Assert.That(robot.IsAlly, Is.True);
            Assert.That(robot.Brain.TargetId, Is.Not.EqualTo(world.Big.Id));
            Assert.That(robot.Health, Is.EqualTo(robot.MaxHealth));
        }

        [Test]
        public void PersonIsShockedInstead()
        {
            TestWorld world = GearWorld.Of(Hacker, "############", "#A....n....#", "############");
            world.Big.Ability.HackProgram = HackProgram.Short;
            world.Step(1, GearWorld.Ability(world.Npc.Pos));
            Assert.That(world.Npc.IsAlly, Is.False);
            Assert.That(world.Npc.Health, Is.LessThan(world.Npc.MaxHealth));
            Assert.That(world.Npc.Status.Left(StatusKind.Stunned), Is.GreaterThan(1f));
        }

        [Test]
        public void PeacefulCivilianIsNoTarget()
        {
            TestWorld world = GearWorld.Of(Hacker, "############", "#A....u....#", "############");
            world.Step(1, GearWorld.Ability(world.Npc.Pos));
            Assert.That(world.CountEvents(SimEventKind.Refused), Is.EqualTo(1));
            Assert.That(world.Big.Ability.CooldownLeft, Is.EqualTo(0f));
        }

        [Test]
        public void WallsHideTargetsAndEmptyMemoryRefuses()
        {
            TestWorld world = GearWorld.Of(Hacker, "############", "#A..#.n....#", "############");
            world.Step(1, Inputs.AimAt(world.Npc.Pos));
            Assert.That(world.Big.Ability.HackKind, Is.EqualTo(HackTargetKind.None));

            world = GearWorld.Of(Hacker, "############", "#A....n....#", "############");
            world.Step();
            world.Big.Ability.Memory = 0f;
            world.Step(1, GearWorld.Ability(world.Npc.Pos));
            Assert.That(world.Events.Last(e => e.Kind == SimEventKind.Refused).Key, Is.EqualTo("refusals.not_enough_memory"));
            Assert.That(world.Npc.Health, Is.EqualTo(world.Npc.MaxHealth));
        }

        [Test]
        public void MemoryRecharges()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            world.Step();
            world.Big.Ability.Memory = 0f;
            world.Step(Sim.TickRate);
            Assert.That(world.Big.Ability.Memory, Is.EqualTo(GearWorld.AbilityValue(Hacker, "memoryPerSecond")).Within(0.02f));
        }

        [Test]
        public void LooksDecideBetweenTwoTargets()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop upper = GearWorld.AddProp(world, "camera", world.Big.Pos + new Vec2(220f, -40f));
            Prop lower = GearWorld.AddProp(world, "camera", world.Big.Pos + new Vec2(220f, 50f));
            world.Step(1, Inputs.AimAt(upper.Pos));
            Assert.That(world.Big.Ability.HackTargetId, Is.EqualTo(upper.Id));
            world.Step(1, Inputs.AimAt(lower.Pos));
            Assert.That(world.Big.Ability.HackTargetId, Is.EqualTo(lower.Id));
        }
    }
}
