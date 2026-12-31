using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft jede Auftragsart, den Lohn, die Texte und den Aufzug.</summary>
    public sealed class ObjectiveTests
    {
        [Test]
        public void KillIsDoneWhenTheTargetFallsAndPaysOnce()
        {
            TestWorld world = RunWorlds.Room();
            Npc target = RunWorlds.AddNpc(world, TestContent.Dummy, world.Spot('2'));
            float normal = target.MaxHealth;
            Objective objective = RunWorlds.AddObjective(world, "kill", target.Id);
            Assert.That(target.MaxHealth, Is.GreaterThan(normal), "Die Zielperson ist zäher.");
            Assert.That(target.Affixes.Count, Is.EqualTo(1));
            Assert.That(objective.Title + objective.Description, Does.Not.Contain("{"));

            world.Step(5);
            Assert.That(objective.IsResolved, Is.False);

            int before = world.Context.Run.Credits;
            world.Hit(target, 100000f);
            world.Step(5);
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Done));
            Assert.That(objective.State.WasSilent, Is.True);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(before + objective.State.RewardCredits));
        }

        [Test]
        public void DestroyCountsEveryTarget()
        {
            TestWorld world = RunWorlds.Room();
            Prop first = RunWorlds.AddProp(world, "generator", world.Spot('1'));
            Prop second = RunWorlds.AddProp(world, "generator", world.Spot('2'));
            Objective objective = RunWorlds.AddObjective(world, "destroy", first.Id, second.Id);
            PropDamageService.Damage(world.Context, first, 100000f, 0, SourceSide.Brother);
            world.Step();
            Assert.That(objective.State.Progress, Is.EqualTo(1));
            Assert.That(objective.IsResolved, Is.False);
            PropDamageService.Damage(world.Context, second, 100000f, 0, SourceSide.Brother);
            world.Step();
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Done));
        }

        [TestCase("hack", "mainframe", true)]
        [TestCase("steal", "safe", true)]
        public void UsingTheDeviceFinishesTheJob(string id, string prop, bool isLoud)
        {
            TestWorld world = RunWorlds.Room();
            Prop device = RunWorlds.AddProp(world, prop, world.Spot('1'));
            Objective objective = RunWorlds.AddObjective(world, id, device.Id);
            float seconds = device.Def.Interaction.HoldSeconds;
            world.Step((int)(seconds * 0.5f * Sim.TickRate), RunWorlds.HoldUse);
            Assert.That(objective.IsResolved, Is.False);
            Assert.That(world.StepUntil(() => objective.IsResolved, seconds, RunWorlds.HoldUse), Is.True);
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Done));
            Assert.That(world.Floor.Alarm.Count, Is.EqualTo(isLoud ? 1 : 0));
            Assert.That(objective.State.WasSilent, Is.False);
        }

        [Test]
        public void SafeWithKeycardOpensAtOnceAndSilently()
        {
            TestWorld world = RunWorlds.Room();
            Prop safe = RunWorlds.AddProp(world, "safe", world.Spot('1'));
            Objective objective = RunWorlds.AddObjective(world, "steal", safe.Id);
            LoadoutService.AddItem(world.Big.Inventory.ItemList, PickupKeys.Keycard, 1);
            RunWorlds.Use(world);
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Done));
            Assert.That(world.Floor.Alarm.Count, Is.Zero);
            Assert.That(world.Big.Inventory.CountOf(PickupKeys.Keycard), Is.Zero);
        }

        [Test]
        public void HostageIsFreedByTalkingOnce()
        {
            TestWorld world = RunWorlds.Room();
            Npc hostage = RunWorlds.AddNpc(world, "hostage", world.Spot('1'), SpawnRole.Hostage);
            Objective objective = RunWorlds.AddObjective(world, "rescue", hostage.Id);
            RunWorlds.Use(world);
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Done));
        }

        [Test]
        public void DeadHostageFailsTheJobButTheElevatorStillOpens()
        {
            TestWorld world = RunWorlds.Room();
            Npc hostage = RunWorlds.AddNpc(world, "hostage", world.Spot('2'), SpawnRole.Hostage);
            Objective objective = RunWorlds.AddObjective(world, "rescue", hostage.Id);
            int before = world.Context.Run.Credits;
            world.Step();
            Assert.That(world.Floor.Elevator.IsOpen, Is.False);
            world.Hit(hostage, 100000f);
            world.Step(2);
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Failed));
            Assert.That(world.Context.Run.Credits, Is.EqualTo(before));
            Assert.That(world.Floor.Elevator.IsOpen, Is.True);
        }

        [Test]
        public void BossIsDefeated()
        {
            TestWorld world = RunWorlds.Room(5);
            Npc boss = RunWorlds.AddNpc(world, TestContent.Dummy, world.Spot('2'), SpawnRole.Boss);
            Objective objective = RunWorlds.AddObjective(world, "boss", boss.Id);
            Assert.That(objective.Title, Does.Contain(boss.Name));
            world.Hit(boss, 100000f);
            world.Step(2);
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Done));
        }

        [Test]
        public void SideJobNeverBlocksTheElevatorAndCountsOnlyKillsOfTheBrothers()
        {
            TestWorld world = RunWorlds.Room();
            Npc[] gang = Enumerable.Range(0, 3).Select(_ => RunWorlds.AddNpc(world, "thug", world.Spot('2'))).ToArray();
            Objective job = ObjectiveSystem.AddSide(world.Context, world.Context.Content.Objectives["gang_hunt"]);
            Assert.That(job.State.Total, Is.EqualTo(3), "Nie mehr verlangen, als da sind.");
            world.Step();
            Assert.That(world.Floor.Elevator.IsOpen, Is.True);

            world.Hit(gang[0], 100000f, SourceSide.World);
            world.Step(2);
            Assert.That(job.State.Progress, Is.Zero);
            world.Hit(gang[1], 100000f, SourceSide.Brother, sourceId: world.Big.Id);

            // Die Tötung durch einen Bruder hält die Welt kurz an.
            Assert.That(world.StepUntil(() => job.State.Progress > 0, 0.3f), Is.True);
            Assert.That(job.State.Progress, Is.EqualTo(1));
        }

        [Test]
        public void ElevatorWaitsForBothBrothers()
        {
            TestWorld world = RunWorlds.Room();
            world.Step();
            Assert.That(world.Floor.Elevator.IsOpen, Is.True);
            MotionService.Teleport(world.Big, world.Spot('E'));
            world.Step(3 * Sim.TickRate);
            Assert.That(world.Floor.Outcome, Is.EqualTo(FloorOutcome.Running), "Einer allein fährt nicht.");

            world.Hit(world.Small, 100000f);
            world.Step(3 * Sim.TickRate);
            Assert.That(world.Floor.Outcome, Is.EqualTo(FloorOutcome.Running), "Ein liegender Bruder bleibt nie zurück.");
            HealService.Revive(world.Context, world.Small, 1f, 0f, 0, "test");
            MotionService.Teleport(world.Small, world.Spot('E'));
            Assert.That(world.StepUntil(() => world.Floor.Outcome == FloorOutcome.Completed, 3f), Is.True);
        }
    }
}
