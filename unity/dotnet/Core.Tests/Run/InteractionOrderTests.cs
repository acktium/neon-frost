using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, was die Aktionstaste zuerst meint: Aufhelfen, dann den Auftrag, dann Schlösser und Beiläufiges.</summary>
    public sealed class InteractionOrderTests
    {
        [TestCase(1)]
        [TestCase(7)]
        public void TheObjectiveBeatsAFindAndACloserThing(int floor)
        {
            TestWorld world = RunWorlds.Room(floor);
            Prop safe = RunWorlds.AddProp(world, "safe", world.Spot('2') + new Vec2(60f, 0f));
            RunWorlds.AddProp(world, "vending", world.Spot('2') + new Vec2(-20f, 0f));
            MotionService.Teleport(world.Big, world.Spot('2') + new Vec2(14f, 0f));
            Pickup kit = Lay(world, "medkit", world.Big.Pos);
            Assert.That(TargetOf(world), Is.EqualTo(kit.Id), "Ohne Auftrag gilt der Fund.");
            RunWorlds.AddObjective(world, "steal", safe.Id);
            Assert.That(TargetOf(world), Is.EqualTo(safe.Id));
        }

        [Test]
        public void TheObjectiveReachesABitFurther()
        {
            TestWorld world = RunWorlds.Room();
            Prop safe = RunWorlds.AddProp(world, "safe", world.Spot('2'));
            float gap = (world.Context.Tuning.Interaction.PropRangePx + world.Context.Tuning.Interaction.ObjectiveRangePx) * 0.5f;
            MotionService.Teleport(world.Big, new Vec2(safe.Body.Left - gap, safe.Body.Center.Y));
            Assert.That(TargetOf(world), Is.Zero);
            RunWorlds.AddObjective(world, "steal", safe.Id);
            Assert.That(TargetOf(world), Is.EqualTo(safe.Id));
        }

        [Test]
        public void TheHostageBeatsACloserStranger()
        {
            TestWorld world = RunWorlds.Room();
            Npc barkeeper = RunWorlds.AddNpc(world, "barkeeper", world.Big.Pos + new Vec2(20f, 0f));
            RunWorlds.AddStation(world, "bar", barkeeper);
            Npc hostage = RunWorlds.AddNpc(world, "hostage", world.Big.Pos + new Vec2(-40f, 0f), SpawnRole.Hostage);
            Assert.That(TargetOf(world), Is.EqualTo(barkeeper.Id), "Ohne Auftrag gilt der Nächste.");
            RunWorlds.AddObjective(world, "rescue", hostage.Id);
            Assert.That(TargetOf(world), Is.EqualTo(hostage.Id));
        }

        [Test]
        public void HelpingUpBeatsTheObjective()
        {
            TestWorld world = RunWorlds.Room(2);
            Prop safe = RunWorlds.AddProp(world, "safe", world.Big.Pos + new Vec2(40f, 0f));
            RunWorlds.AddObjective(world, "steal", safe.Id);
            MotionService.Teleport(world.Small, world.Big.Pos + new Vec2(0f, 30f));
            world.Small.InvulnerableLeft = 0f;
            world.Hit(world.Small, 100000f);
            world.Step();
            Assert.That(world.Small.IsDowned, Is.True);
            Assert.That(TargetOf(world), Is.EqualTo(world.Small.Id));
        }

        [Test]
        public void SwappingAGunInFrontOfATerminalHappensOnceThenTheTerminalCounts()
        {
            TestWorld world = RunWorlds.Room(3);
            Prop terminal = RunWorlds.AddProp(world, "terminal", world.Spot('2') + new Vec2(70f, 0f));
            MotionService.Teleport(world.Big, new Vec2(terminal.Body.Left - 40f, terminal.Body.Center.Y));
            string[] guns = TestContent.Real.Weapons.All.Where(gun => gun.MagazineSize > 0).Select(gun => gun.Id).Take(5).ToArray();
            foreach (string gun in guns.Take(WeaponState.MaxGuns))
            {
                Lay(world, gun, world.Big.Pos);
                RunWorlds.Use(world);
            }

            world.Floor.PickupList.Clear();
            string last = guns.First(gun => world.Big.Weapons.Guns.All(slot => slot.Def.Id != gun));
            Pickup lying = Lay(world, last, world.Big.Pos + new Vec2(-10f, 0f));
            Assert.That(TargetOf(world), Is.EqualTo(lying.Id));
            RunWorlds.Use(world);
            Assert.That(world.Big.Weapons.Guns.Any(slot => slot.Def.Id == last), Is.True);
            Assert.That(world.Floor.PickupList.Count(pickup => pickup.IsLaidDown && !pickup.Removed), Is.EqualTo(1));
            Assert.That(TargetOf(world), Is.EqualTo(terminal.Id), "Kein endloses Tauschen.");
            MotionService.Teleport(world.Big, world.Big.Pos - new Vec2(38f, 0f));
            Assert.That(world.Floor.FindPickup(TargetOf(world))?.IsLaidDown, Is.True, "Ein Schritt zurück, und sie ist wieder zu haben.");
        }

        private static Pickup Lay(TestWorld world, string item, Vec2 pos)
        {
            Pickup pickup = LootService.Drop(world.Context, item, pos);
            pickup.Pos = pos;
            world.Floor.NewPickups.Remove(pickup);
            world.Floor.PickupList.Add(pickup);
            return pickup;
        }

        private static int TargetOf(TestWorld world)
        {
            return InteractionList.TryFind(world.Context, world.Big, out InteractionTarget target) ? target.Id : 0;
        }
    }
}
