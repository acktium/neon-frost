using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft den Bau der Ebene aus echten Karten und die Grundfragen an die Welt.</summary>
    public sealed class FloorBuilderTests
    {
        private static IEnumerable<string> AllLevels => TestContent.Real.Levels.Ids;

        [TestCaseSource(nameof(AllLevels))]
        public void EveryLevelBuildsAndRunsForFiveSeconds(string level)
        {
            ContentDb content = TestContent.Real;
            int floor = content.Levels[level].Floor;
            var driver = new SimDriver(content, new RunSetup(7, "runner", "ghost", startFloor: floor, level: level), 11);
            Assert.That(driver.Session.Floor.Npcs.Count, Is.EqualTo(content.Levels[level].Spawns.Count));
            Assert.That(driver.Session.Floor.Players.Count, Is.EqualTo(2));
            driver.Run(300);
            Assert.That(driver.Session.Phase, Is.EqualTo(SessionPhase.Floor));
        }

        [Test]
        public void FirstFloorHasBothBrothersWithTheirStartWeapons()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "runner", "ghost"));
            Player big = session.Floor.PlayerOf(BrotherId.Big);
            ClassDef runner = TestContent.Real.Classes["runner"];
            Assert.That(session.Floor.Number, Is.EqualTo(1));
            Assert.That(big.Weapons.Guns.Select(gun => gun.Def.Id), Is.EqualTo(runner.Guns));
            Assert.That(big.Weapons.Melee.Id, Is.EqualTo(runner.Melee));
            Assert.That(big.Health, Is.EqualTo(runner.Health));
            Assert.That(session.Floor.PlayerOf(BrotherId.Small).Class.Id, Is.EqualTo("ghost"));
        }

        [Test]
        public void IdsAreUniqueAndListsAreSorted()
        {
            FloorState floor = GameSession.StartRun(TestContent.Real, new RunSetup(3, "runner", "ghost")).Floor;
            int[] ids = floor.Players.Select(player => player.Id).Concat(floor.Props.Select(prop => prop.Id))
                .Concat(floor.Doors.Select(door => door.Id)).Concat(floor.Npcs.Select(npc => npc.Id))
                .Concat(floor.Pickups.Select(pickup => pickup.Id)).ToArray();
            Assert.That(ids, Is.Ordered);
            Assert.That(ids, Is.Unique);
        }

        [Test]
        public void ContentWithoutAProgrammedBlockIsNamed()
        {
            FloorState floor = GameSession.StartRun(TestContent.Real, new RunSetup(3, "runner", "ghost")).Floor;
            foreach (Npc npc in floor.Npcs.Where(npc => !npc.IsBoss))
            {
                bool isProgrammed = PlannedBrains.All.All(block => block.TypeName != TestContent.Real.Enemies[npc.Kind].Brain.TypeName);
                Assert.That(isProgrammed || floor.NotProgrammed.Any(line => line.StartsWith(npc.Kind + ":")), Is.True, npc.Kind);
            }
        }

        [Test]
        public void ObjectiveTextsNameTheFigureThatCarriesTheName()
        {
            ContentDb content = TestContent.Real;
            LevelDef level = content.Levels.All.First(entry => entry.Objectives.Any(objective => objective.TargetName.Length > 0));
            var setup = new RunSetup(5, "runner", "ghost", startFloor: level.Floor, level: level.Id);
            FloorState floor = GameSession.StartRun(content, setup).Floor;
            Assert.That(floor.Objectives.Count, Is.EqualTo(level.Objectives.Count));
            for (int i = 0; i < level.Objectives.Count; i++)
            {
                Objective objective = floor.Objectives[i];
                string name = level.Objectives[i].TargetName;
                Assert.That(objective.Title + objective.Description, Does.Not.Contain("{"));
                Assert.That(objective.Title, Is.Not.Empty);
                Assert.That(objective.Description, Is.Not.Empty);
                if (name.Length > 0)
                {
                    Assert.That(floor.FindNpc(objective.Targets[0]).Name, Is.EqualTo(name));
                }
            }
        }

        [Test]
        public void AShopKnowsThePricedGoodsOfItsRoom()
        {
            ContentDb content = TestContent.Real;
            LevelDef level = content.Levels.All.First(entry => entry.Stations.Any(station => station.Kind == StationKind.Shop)
                && entry.Pickups.Any(pickup => pickup.PriceCredits > 0));
            var setup = new RunSetup(5, "runner", "ghost", startFloor: level.Floor, level: level.Id);
            FloorState floor = GameSession.StartRun(content, setup).Floor;
            Station shop = floor.Stations.All.First(station => station.Level.Kind == StationKind.Shop);
            int[] priced = floor.Pickups.Where(pickup => pickup.PriceCredits > 0
                && floor.RoomAt(pickup.Pos)?.Id == shop.Level.Room).Select(pickup => pickup.Id).ToArray();
            Assert.That(shop.Offers, Is.EqualTo(priced));
        }
    }
}
