using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, was Besiegte und Geöffnetes fallen lassen.</summary>
    public sealed class LootTests
    {
        [Test]
        public void MostFightersDropNoWeaponAndNobodyDropsABasicOne()
        {
            TestWorld world = RunWorlds.Room();
            Npc thug = RunWorlds.AddNpc(world, "thug", world.Spot('2'));
            const int Kills = 400;
            for (int i = 0; i < Kills; i++)
            {
                LootService.DropFrom(world.Context, thug);
            }

            int guns = world.Floor.NewPickups.Count(pickup => world.Context.Content.Weapons.Contains(pickup.Item));
            Assert.That(guns, Is.LessThan(Kills / 4));
            Assert.That(world.Floor.NewPickups.Any(pickup => world.Context.Content.Weapons.Contains(pickup.Item)
                && world.Context.Content.Weapons[pickup.Item].Tier == 0), Is.False);
            Assert.That(world.Floor.NewPickups.Any(pickup => pickup.Item == PickupKeys.Ammo), Is.True);
        }

        [Test]
        public void BossGivesAUsedChipBackButNeverMoreThanTheLimit()
        {
            TestWorld world = RunWorlds.Room(5);
            RunState run = world.Context.Run;
            string kind = world.Context.Content.Bosses.All[0].Id;
            run.Chips = run.MaxChips - 1;
            Npc first = RunWorlds.AddNpc(world, kind, world.Spot('2'), SpawnRole.Boss);
            Npc second = RunWorlds.AddNpc(world, kind, world.Spot('2'), SpawnRole.Boss);
            HealService.Initialize(first, 0f, first.MaxHealth);
            world.Step();
            Assert.That(run.Chips, Is.EqualTo(run.MaxChips));
            HealService.Initialize(second, 0f, second.MaxHealth);
            world.Step();
            Assert.That(run.Chips, Is.EqualTo(run.MaxChips));
        }

        [Test]
        public void OnlyProgrammedImplantsAreOffered()
        {
            TestWorld world = RunWorlds.Room();
            var rng = new Rng(3);
            for (int i = 0; i < 50; i++)
            {
                ModDef mod = LootRolls.PickMod(world.Context, rng);
                Assert.That(mod == null || world.Context.Blocks.CanOffer(mod), Is.True);
            }
        }
    }
}
