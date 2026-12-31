using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, was zu Beginn einer Ebene ausliegt: Waffe nahe dem Start, Credits und knappe Heilung.</summary>
    public sealed class FloorLootTests
    {
        private static readonly string[] Healing = { "medkit", "cookie", "gluehwein", "shield" };

        private static LootTuning Loot => TestContent.Real.Tuning.Loot;
        private static IEnumerable<LevelDef> Levels => TestContent.Real.Levels.All;

        [Test]
        public void EveryEarlyMapHasOneEarlyGunNearTheStart()
        {
            foreach (LevelDef level in Levels)
            {
                LevelPickup[] marked = level.Pickups.Where(pickup => pickup.IsEarlyGun).ToArray();
                Assert.That(marked.Length, Is.EqualTo(level.Floor <= Loot.EarlyFloors ? 1 : 0), level.Id);
                Assert.That(marked.All(pickup => Math.Vec2.Distance(pickup.Position, level.BigStart) < 320f), Is.True, level.Id);
            }
        }

        [TestCase("smg", 1)]
        [TestCase("shotgun", 1)]
        [TestCase("rifle", 2)]
        [TestCase("tesla", 3)]
        public void EarlyGunIsNeverOneTheBrothersCarry(string owned, int floor)
        {
            IReadOnlyList<string> allowed = floor == 1 ? Loot.EarlyGunsFirstFloor : Loot.EarlyGuns;
            foreach (LevelDef level in Levels.Where(level => level.Floor == floor))
            {
                LevelPickup marked = level.Pickups.Single(pickup => pickup.IsEarlyGun);
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    FloorContext c = RealFloor.Of(level, seed, owned);
                    IEnumerable<string> carried = c.Floor.Players.SelectMany(player => player.Weapons.Guns).Select(gun => gun.Def.Id);
                    string[] left = allowed.Except(carried).ToArray();
                    Pickup lying = c.Floor.Pickups.SingleOrDefault(pickup => pickup.Pos == marked.Position);
                    Assert.That(lying == null, Is.EqualTo(left.Length == 0), level.Id);
                    Assert.That(lying == null || left.Contains(lying.Item), Is.True, level.Id + " " + lying?.Item);
                }
            }
        }

        [Test]
        public void CreditsOnTheFloorFollowTheTuning()
        {
            foreach (LevelDef level in Levels.Where(level => level.Pickups.Any(pickup => pickup.Item == PickupKeys.Credits)))
            {
                FloorContext c = RealFloor.Of(level);
                foreach (LevelPickup marked in level.Pickups.Where(pickup => pickup.Item == PickupKeys.Credits))
                {
                    Assert.That(c.Floor.Pickups.Single(pickup => pickup.Pos == marked.Position).Amount,
                        Is.EqualTo(Loot.FloorCredits + Loot.FloorCreditsPerFloor * level.Floor), level.Id);
                }
            }
        }

        [Test]
        public void FreeHealingOnTheMapsIsThinnedOutAndWaresAreNot()
        {
            int planned = 0;
            int lying = 0;
            foreach (LevelDef level in Levels)
            {
                planned += 8 * level.Pickups.Count(pickup => pickup.PriceCredits == 0 && Healing.Contains(pickup.Item));
                int wares = level.Pickups.Count(pickup => pickup.PriceCredits > 0 && Healing.Contains(pickup.Item));
                for (ulong seed = 1; seed <= 8; seed++)
                {
                    Pickup[] found = RealFloor.Of(level, seed).Floor.Pickups.Where(pickup => Healing.Contains(pickup.Item)).ToArray();
                    lying += found.Count(pickup => pickup.PriceCredits == 0);
                    Assert.That(found.Count(pickup => pickup.PriceCredits > 0), Is.EqualTo(wares), level.Id);
                }
            }

            Assert.That(planned, Is.GreaterThan(400));
            Assert.That(lying / (float)planned, Is.EqualTo(Loot.HealingKeepChance).Within(0.06f));
        }
    }
}
