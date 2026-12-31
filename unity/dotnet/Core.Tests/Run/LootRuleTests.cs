using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die Beuteregeln über viele feste Würfe: Munition, knappe Heilung, Credits und den Ort des Funds.</summary>
    public sealed class LootRuleTests
    {
        private const int Rolls = 8000;

        // Munition fällt auch als Ersatz für nicht behaltene Heilung, das aber selten.
        [TestCase(1, 0.27f)]
        [TestCase(3, 0.27f)]
        [TestCase(5, 0.22f)]
        public void EarlyFightersDropMoreAmmo(int floor, float expected)
        {
            TestWorld world = RunWorlds.Room(floor);
            Npc thug = RunWorlds.AddNpc(world, "thug", world.Spot('2'));
            for (int i = 0; i < Rolls; i++)
            {
                LootService.DropFrom(world.Context, thug);
            }

            Assert.That(ShareOf(world, PickupKeys.Ammo), Is.EqualTo(expected + 0.006f).Within(0.016f));
        }

        [TestCase("medkit")]
        [TestCase("cookie")]
        [TestCase("gluehwein")]
        [TestCase("shield")]
        public void RolledHealingIsScarce(string item)
        {
            TestWorld world = RunWorlds.Room();
            for (int i = 0; i < Rolls; i++)
            {
                LootRolls.DropItem(world.Context, world.Spot('2'));
            }

            int all = TestContent.Db.Items.All.Sum(entry => entry.LootWeight);
            float expected = Loot.HealingKeepChance * TestContent.Db.Items[item].LootWeight / all;
            Assert.That(ShareOf(world, item), Is.EqualTo(expected).Within(0.012f));
        }

        [Test]
        public void SnowmanAndCrateGiveHealingAsRarelyAsFighters()
        {
            TestWorld world = RunWorlds.Room();
            Prop snowman = RunWorlds.AddProp(world, "snowman", world.Spot('2'));
            for (int i = 0; i < Rolls; i++)
            {
                LootService.DropFrom(world.Context, snowman);
            }

            Assert.That(ShareOf(world, "cookie"), Is.EqualTo(0.5f * Loot.HealingKeepChance).Within(0.02f));

            world = RunWorlds.Room();
            Prop crate = RunWorlds.AddProp(world, "crate", world.Spot('2'));
            for (int i = 0; i < Rolls; i++)
            {
                LootService.DropFrom(world.Context, crate);
            }

            // 0,1 mal vier von elf Plätzen; ohne Ausdünnen wären es 0,036.
            float medkits = ShareOf(world, "medkit") + ShareOf(world, "cookie");
            Assert.That(medkits, Is.EqualTo(0.1f * 4f / 11f * Loot.HealingKeepChance).Within(0.007f));
        }

        [Test]
        public void OnlyFightersPayTheHigherCredits()
        {
            TestWorld world = RunWorlds.Room();
            Assert.That(HighestCredits(world, "civilian", SpawnRole.None), Is.EqualTo(TestContent.Db.Enemies["civilian"].CreditsMax));
            Assert.That(HighestCredits(world, "thug", SpawnRole.None),
                Is.EqualTo((int)(TestContent.Db.Enemies["thug"].CreditsMax * Loot.CreditsFactor)));
            Assert.That(HighestCredits(world, "krampus", SpawnRole.Boss),
                Is.EqualTo(TestContent.Db.Bosses["krampus"].CreditsMax + Loot.BossCredits));
        }

        /// <summary>Genau die Arten, die Elite sein können, zahlen den Aufschlag und würfeln Beute; Bewohner und Klone nicht.</summary>
        [Test]
        public void TheSurchargeAndTheRollBelongToTheElevenFighterKinds()
        {
            var paying = new List<string>();
            var rolling = new List<string>();
            foreach (Defs.EnemyDef enemy in TestContent.Real.Enemies.All)
            {
                TestWorld world = RunWorlds.Room();
                int highest = HighestCredits(world, enemy.Id, SpawnRole.None);
                if (highest > enemy.CreditsMax)
                {
                    paying.Add(enemy.Id);
                }

                Npc victim = world.Floor.NpcList.Last();
                if (HasRolled(world, victim))
                {
                    rolling.Add(enemy.Id);
                }
            }

            string[] fighters = TestContent.Real.Enemies.All.Where(enemy => enemy.CanBeElite).Select(enemy => enemy.Id).ToArray();
            Assert.That(fighters.Length, Is.EqualTo(11));
            Assert.That(paying, Is.EquivalentTo(fighters));
            Assert.That(rolling, Is.EquivalentTo(fighters));
        }

        private static bool HasRolled(TestWorld world, Npc victim)
        {
            for (int i = 0; i < 500; i++)
            {
                world.Floor.NewPickups.Clear();
                LootService.DropFrom(world.Context, victim);
                if (world.Floor.NewPickups.Any(pickup => pickup.Item != PickupKeys.Credits))
                {
                    return true;
                }
            }

            return false;
        }

        [TestCase('D')]
        [TestCase('L')]
        public void NothingFallsIntoADoorway(char kind)
        {
            var world = new TestWorld("##########", "#A..D...2#".Replace('D', kind), "#...#....#", "##########");
            Door door = world.Floor.Doors[0];
            Vec2 center = world.Context.Map.CenterOf(door.TileX, door.TileY);
            foreach (bool isOpen in new[] { true, false })
            {
                if (isOpen)
                {
                    DoorActions.Open(world.Context, door, 0, 9f, 0f, false);
                }
                else
                {
                    DoorActions.TryClose(world.Context, door, 0, 0f);
                }

                foreach (Vec2 offset in new[] { Vec2.Zero, new Vec2(20f, 0f), new Vec2(-20f, 5f) })
                {
                    Pickup pickup = LootService.Drop(world.Context, PickupKeys.Ammo, center + offset);
                    Assert.That(world.Context.Map.ToTile(pickup.Pos.X), Is.Not.EqualTo(door.TileX));
                    Assert.That(Vec2.Distance(pickup.Pos, center), Is.LessThan(60f), "Er bleibt in Griffweite.");
                    Assert.That(Collision.IsFree(world.Floor, pickup.Pos, 6f), Is.True);
                }
            }
        }

        private static LootTuning Loot => TestContent.Db.Tuning.Loot;

        private static float ShareOf(TestWorld world, string item)
        {
            return world.Floor.NewPickups.Count(pickup => pickup.Item == item) / (float)Rolls;
        }

        private static int HighestCredits(TestWorld world, string kind, SpawnRole role)
        {
            Npc victim = RunWorlds.AddNpc(world, kind, world.Spot('2'), role);
            int highest = 0;
            for (int i = 0; i < 1000; i++)
            {
                world.Floor.NewPickups.Clear();
                LootService.DropFrom(world.Context, victim);
                foreach (Pickup pickup in world.Floor.NewPickups.Where(pickup => pickup.Item == PickupKeys.Credits))
                {
                    highest = System.Math.Max(highest, pickup.Amount);
                }
            }

            return highest;
        }
    }
}
