using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Items;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, dass der Kern meldet und vorher sagt, was geschieht, und dass E das meint, wovor man steht.</summary>
    public sealed class ExplainTests
    {
        [Test]
        public void AWeaponOnTheGroundNeverStealsTheKeyFromADevice()
        {
            TestWorld world = RunWorlds.Room();
            Prop terminal = RunWorlds.AddProp(world, "terminal", world.Big.Pos + new Vec2(40f, 0f));
            Pickup gun = Lay(world, "shotgun");
            MotionService.Teleport(world.Big, PropInteraction.EdgeOf(terminal, world.Big) - new Vec2(20f, 0f));
            gun.Pos = world.Big.Pos;
            Assert.That(TargetOf(world), Is.EqualTo(terminal.Id), "Direkt am Gerät gilt das Gerät.");

            MotionService.Teleport(world.Big, world.Big.Pos - new Vec2(24f, 0f));
            gun.Pos = world.Big.Pos - new Vec2(10f, 0f);
            Assert.That(TargetOf(world), Is.EqualTo(gun.Id), "Einen Schritt weiter weg gilt das Nähere: die Waffe.");
        }

        [Test]
        public void AWeaponNeverStealsTheKeyFromAPersonButOtherFindsComeFirst()
        {
            TestWorld world = RunWorlds.Room();
            Npc talker = RunWorlds.AddNpc(world, "fixer", world.Big.Pos + new Vec2(34f, 0f));
            RunWorlds.AddStation(world, "fixer", talker);
            if (!new PersonInteraction().TryFind(world.Context, world.Big, out InteractionTarget _))
            {
                Assert.Fail("Der Auftraggeber bietet nichts an.");
            }

            Pickup find = Lay(world, "shotgun");
            find.Pos = world.Big.Pos;
            Assert.That(TargetOf(world), Is.EqualTo(talker.Id));
            Pickup kit = Lay(world, "medkit");
            kit.Pos = world.Big.Pos;
            find.Removed = true;
            Assert.That(TargetOf(world), Is.EqualTo(kit.Id));
        }

        [Test]
        public void ThePsychoIsAnnouncedOncePerFloor()
        {
            TestWorld world = RunWorlds.Room();
            Npc first = RunWorlds.AddNpc(world, "thug", world.Spot('1'), SpawnRole.Psycho);
            Npc second = RunWorlds.AddNpc(world, "thug", world.Spot('1') + new Vec2(40f, 0f), SpawnRole.Psycho);
            Brains.CombatMoves.EnterCombat(world.Context, first, world.Big);
            Brains.CombatMoves.EnterCombat(world.Context, second, world.Big);
            Assert.That(Count(world, "notices.psycho_near"), Is.EqualTo(1));
            Assert.That(Count(world, "alarm"), Is.EqualTo(1));
        }

        [Test]
        public void ThePsychoAlwaysSaysWhatIsLeftOfHim()
        {
            int mods = 0;
            int others = 0;
            for (int i = 0; i < 60; i++)
            {
                TestWorld world = RunWorlds.Room(1 + i % 5);
                for (int skip = 0; skip < i; skip++)
                {
                    world.Context.Loot.Chance(0.5f);
                }

                LootService.DropFrom(world.Context, RunWorlds.AddNpc(world, "thug", world.Spot('1'), SpawnRole.Psycho));
                bool isMod = world.Floor.PickupList.Concat(world.Floor.NewPickups).Any(pickup => pickup.Item == PickupKeys.Mod);
                Assert.That(Count(world, "notices.psycho_mod"), Is.EqualTo(isMod ? 1 : 0));
                Assert.That(Count(world, "notices.psycho_burnt") + Count(world, "notices.psycho_credits"), Is.EqualTo(isMod ? 0 : 1));
                mods += isMod ? 1 : 0;
                others += isMod ? 0 : 1;
            }

            Assert.That(mods, Is.GreaterThan(0));
            Assert.That(others, Is.GreaterThan(0));
        }

        [Test]
        public void ReplacedWeaponIsExactlyTheOneThatDrops()
        {
            TestWorld world = RunWorlds.Room();
            foreach (string item in new[] { "shotgun", "katana", "railgun" })
            {
                Defs.WeaponDef told = PickupService.ReplacedBy(world.Big, world.Context.Content.Weapons[item]);
                string[] before = Carried(world.Big);
                Pickup lying = Lay(world, item);
                Assert.That(PickupService.TryTake(world.Context, world.Big, lying), Is.True, item);
                string[] gone = before.Except(Carried(world.Big)).Where(id => id != "fist").ToArray();
                Assert.That(gone, Is.EqualTo(told == null ? new string[0] : new[] { told.Id }), item);
            }
        }

        [Test]
        public void BrowsingItemsIsReported()
        {
            TestWorld world = RunWorlds.Room();
            Pockets.Give(world.Big, "medkit", 1);
            Pockets.Give(world.Big, "grenade", 1);
            world.Big.Input.ItemSteps = 1;
            world.Step();
            SimEvent told = world.Events.Last(e => e.Kind == SimEventKind.ItemSelected);
            Assert.That(told.Key, Is.EqualTo(world.Big.Inventory.Current.Item));
        }

        private static Pickup Lay(TestWorld world, string item)
        {
            Pickup lying = LootService.Drop(world.Context, item, world.Big.Pos);
            world.Floor.NewPickups.Remove(lying);
            world.Floor.PickupList.Add(lying);
            return lying;
        }

        private static int TargetOf(TestWorld world)
        {
            Assert.That(InteractionList.TryFind(world.Context, world.Big, out InteractionTarget target), Is.True);
            return target.Id;
        }

        private static int Count(TestWorld world, string key)
        {
            return world.Context.Events.Count(e => e.Key == key);
        }

        private static string[] Carried(Player player)
        {
            return player.Weapons.Guns.Select(gun => gun.Def.Id).Append(player.Weapons.Melee.Id).ToArray();
        }
    }
}
