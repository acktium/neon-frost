using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Weihnachtssegen, Glücksautomat, Söldnerin und was Leute auf Ansprache sagen.</summary>
    public sealed class CityServiceTests
    {
        private static CityTuning Tuning => TestContent.Db.Tuning.City;

        [Test]
        public void TheTreeSellsTheBlessingOnlyAfterItsGiftsAndOnlyOnce()
        {
            TestWorld world = WithTree(3);
            world.Context.Run.Credits = 1000;
            Assert.That(OfferOf(world).TextKey, Is.EqualTo("stations.tree_mild"), "Ebene 3 ist Sommer.");
            RunWorlds.Use(world);
            int gifts = world.CountEvents(SimEventKind.LootDropped);
            InteractionTarget offer = OfferOf(world);
            Assert.That(offer.TextKey, Is.EqualTo("stations.bless"));
            Assert.That(offer.PriceCredits, Is.EqualTo(Tuning.Blessing.PriceCredits + 3 * Tuning.Blessing.PricePerFloor));
            int before = world.Context.Run.Credits;
            RunWorlds.Use(world);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(before), "Ein kurzer Druck, noch vom Beschenken, kauft nichts.");
            Assert.That(world.StepUntil(() => world.Floor.City.IsBlessingBought, 3f, RunWorlds.HoldUse), Is.True);
            Assert.That(before - world.Context.Run.Credits, Is.EqualTo(offer.PriceCredits));
            Assert.That(world.Floor.City.IsBlessingBought, Is.True);
            Assert.That(world.CountEvents(SimEventKind.LootDropped), Is.EqualTo(gifts), "Geschenke gibt es nur einmal.");
            Assert.That(OfferOf(world).TextKey, Is.Not.EqualTo("stations.bless"));
        }

        [Test]
        public void WithoutCreditsThereIsNoBlessing()
        {
            TestWorld world = WithTree(3);
            RunWorlds.Use(world);
            world.Context.Run.Credits = 10;
            Assert.That(OfferOf(world).Refusal, Is.EqualTo("stations.no_credits"));
            RunWorlds.Use(world);
            Assert.That(world.Floor.City.IsBlessingBought, Is.False);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(10));
        }

        [TestCase(6)]
        [TestCase(10)]
        public void ThereIsNoBlessingBeforeABoss(int floor)
        {
            TestWorld world = WithTree(floor);
            world.Context.Run.Credits = 5000;
            RunWorlds.Use(world);
            Assert.That(OfferOf(world).TextKey, Is.Not.EqualTo("stations.bless"));
        }

        [Test]
        public void TheBlessingLiftsTheFirstFallenOnceAndSavesAChip()
        {
            TestWorld world = RunWorlds.Room();
            StationBlessing.Bless(world.Context);
            RunWorlds.KnockDownAll(world);
            int chips = world.Context.Run.Chips;
            world.Step();
            Assert.That(world.Big.IsDowned, Is.False);
            Assert.That(world.Big.Health, Is.EqualTo(world.Big.MaxHealth * Tuning.Blessing.HealthFraction).Within(0.01f));
            Assert.That(world.Big.InvulnerableLeft, Is.GreaterThan(2f));
            Assert.That(world.Small.IsDowned, Is.True, "Er wirkt nur beim Ersten.");
            world.Step(3 * Sim.TickRate);
            Assert.That(world.Context.Run.Chips, Is.EqualTo(chips));
            world.Big.InvulnerableLeft = 0f;
            world.Hit(world.Big, 100000f);
            world.Step();
            Assert.That(world.Big.IsDowned, Is.True);
        }

        [Test]
        public void TheSlotMachineTakesItsStakeAndEmptiesAfterItsPlays()
        {
            TestWorld world = RunWorlds.Room();
            Prop slot = RunWorlds.AddProp(world, "slot", world.Big.Pos + new Vec2(40f, 0f));
            world.Context.Run.Credits = 1000;
            for (int i = 0; i < Tuning.Slot.Plays; i++)
            {
                int before = world.Context.Run.Credits;
                RunWorlds.Use(world);
                int change = world.Context.Run.Credits - before + Tuning.Slot.PriceCredits;
                Assert.That(change % Tuning.Slot.PriceCredits, Is.Zero);
                Assert.That(change, Is.GreaterThanOrEqualTo(0));
            }

            Assert.That(slot.State.IsUsed, Is.True);
            int left = world.Context.Run.Credits;
            RunWorlds.Use(world);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(left));
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Notice && e.Key == "run.slot_empty"), Is.EqualTo(1));
        }

        [Test]
        public void TheOddsAreExactlyThoseOnTheLabelAndLoseALittle()
        {
            CitySlot slot = Tuning.Slot;
            const int Rolls = 10000;
            var counts = new System.Collections.Generic.Dictionary<int, int> { { 0, 0 }, { 1, 0 }, { 2, 0 }, { 4, 0 }, { 10, 0 } };
            for (int i = 0; i < Rolls; i++)
            {
                counts[StationSlot.FactorOf(slot, (i + 0.5f) / Rolls, out string _)]++;
            }

            Assert.That(counts[10] / (float)Rolls, Is.EqualTo(slot.JackpotChance).Within(0.001f));
            Assert.That(counts[4] / (float)Rolls, Is.EqualTo(slot.QuadChance).Within(0.001f));
            Assert.That(counts[2] / (float)Rolls, Is.EqualTo(slot.DoubleChance).Within(0.001f));
            Assert.That(counts[1] / (float)Rolls, Is.EqualTo(slot.BackChance).Within(0.001f));
            float mean = counts.Sum(pair => pair.Key * pair.Value) / (float)Rolls;
            Assert.That(mean, Is.InRange(0.9f, 1f), "Es darf keine Geldquelle sein.");
        }

        [Test]
        public void AlmostEveryMapHasASlotMachineOneCanReach()
        {
            var without = new System.Collections.Generic.List<string>();
            foreach (LevelDef level in TestContent.Real.Levels.All)
            {
                GameSession session = GameSession.StartRun(TestContent.Real,
                    new RunSetup(3, "tank", "runner", startFloor: level.Floor, level: level.Id));
                FloorState floor = session.Floor;
                Prop slot = floor.Props.SingleOrDefault(prop => prop.Def.Id == Tuning.Slot.Prop);
                bool isBossFloor = !string.IsNullOrEmpty(floor.Def.Boss);
                Assert.That(slot == null || !isBossFloor, Is.True, level.Id);
                if (slot == null)
                {
                    if (!isBossFloor)
                    {
                        without.Add(level.Id);
                    }

                    continue;
                }

                int x = floor.Map.ToTile(slot.Pos.X);
                int y = floor.Map.ToTile(slot.Pos.Y);
                foreach (Door door in floor.Doors)
                {
                    Assert.That(System.Math.Max(System.Math.Abs(door.TileX - x), System.Math.Abs(door.TileY - y)),
                        Is.GreaterThan(0), level.Id);
                }

                bool isReachable = false;
                foreach (Vec2 side in new[] { Vec2.Down, Vec2.Right * -1f, Vec2.Right })
                {
                    Vec2 beside = slot.Pos + side * floor.Map.TileSize;
                    isReachable |= Core.World.Collision.IsFree(floor, beside, 14f) && Core.World.PathFinder.TryFind(floor,
                        new Core.World.PathQuery { From = floor.Players[0].Pos, To = beside, CanOpenLocked = true },
                        new System.Collections.Generic.List<Vec2>());
                }

                Assert.That(isReachable, Is.True, level.Id);

                // Wer vorher erreichbar war, ist es mit dem Automaten auch.
                bool[] with = floor.Npcs.Select(npc => CanWalkTo(floor, npc.Pos)).ToArray();
                floor.PropList.Remove(slot);
                floor.PropGrid = new Core.World.PropGrid(floor.Map, floor.PropList);
                for (int i = 0; i < with.Length; i++)
                {
                    Assert.That(with[i] || !CanWalkTo(floor, floor.Npcs[i].Pos), Is.True, level.Id + " " + floor.Npcs[i].Kind);
                }
            }

            // Dort sind Club und Bar neun Kacheln groß und voller Gäste; jeder Platz stünde jemandem im Weg.
            Assert.That(without, Is.SubsetOf(new[] { "e04_v03" }), string.Join(" ", without));
        }

        private static bool CanWalkTo(FloorState floor, Vec2 pos)
        {
            return Core.World.PathFinder.TryFind(floor,
                new Core.World.PathQuery { From = pos, To = floor.Players[0].Pos, CanOpenLocked = true },
                new System.Collections.Generic.List<Vec2>());
        }

        [Test]
        public void TheMercenaryJoinsHealthyAndTougher()
        {
            TestWorld world = RunWorlds.Room(3);
            Npc mercenary = RunWorlds.AddNpc(world, "merc", world.Spot('1'));
            RunWorlds.AddStation(world, "mercenary", mercenary);
            float before = mercenary.MaxHealth;
            world.Hit(mercenary, 5f);
            world.Context.Run.Credits = 1000;
            RunWorlds.Use(world);
            Assert.That(mercenary.IsAlly, Is.True);
            Assert.That(mercenary.MaxHealth, Is.EqualTo(before + 3 * Tuning.MercenaryHealthPerFloor));
            Assert.That(mercenary.Health, Is.EqualTo(mercenary.MaxHealth));
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == "notices.mercenary_joined"), Is.True);
        }

        [Test]
        public void TheBouncerAnswersWhenSpokenToButNotInAFight()
        {
            TestWorld world = RunWorlds.Room();
            Npc bouncer = RunWorlds.AddNpc(world, "bouncer", world.Spot('1'));
            RunWorlds.Use(world);
            Assert.That(world.Events.Last(e => e.Kind == SimEventKind.Bark).Key, Is.EqualTo("barks.bouncer"));
            world.MakeFight(bouncer, world.Big);
            Assert.That(OfferOf(world).TextKey, Is.Not.EqualTo("stations.talk"));
        }

        [Test]
        public void WhenThePowerIsBackPeopleSoundHopeful()
        {
            foreach (bool hasPower in new[] { false, true })
            {
                TestWorld world = RunWorlds.Room();
                RunWorlds.AddNpc(world, "civilian", world.Spot('1'));
                world.Floor.Elevator.IsOpen = hasPower;
                RunWorlds.Use(world);
                Assert.That(world.Events.Last(e => e.Kind == SimEventKind.Bark).Key,
                    Is.EqualTo(hasPower ? "barks.civil_hope" : "barks.civil_idle"));
            }
        }

        private static TestWorld WithTree(int floor)
        {
            TestWorld world = RunWorlds.Room(floor);
            RunWorlds.AddProp(world, "xmas_tree", world.Big.Pos + new Vec2(40f, 0f));
            return world;
        }

        private static InteractionTarget OfferOf(TestWorld world)
        {
            return InteractionList.TryFind(world.Context, world.Big, out InteractionTarget target) ? target : default;
        }
    }
}
