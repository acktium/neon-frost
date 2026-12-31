using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die Zähler des Laufs: jeder zählt genau einmal, und alle überstehen Speichern und Laden.</summary>
    public sealed class RunStatisticsTests
    {
        [Test]
        public void KillsNameTheWeaponButBystandersNever()
        {
            TestWorld world = RunWorlds.Room();
            Kill(world, RunWorlds.AddNpc(world, TestContent.Brawler, world.Spot('2')), TestContent.Club);
            Kill(world, RunWorlds.AddNpc(world, TestContent.Brawler, world.Spot('2')), TestContent.Club);
            Kill(world, RunWorlds.AddNpc(world, TestContent.Dummy, world.Spot('2')), TestContent.Club);
            RunStatistics statistics = world.Context.Run.Statistics;
            Assert.That(statistics.Kills, Is.EqualTo(3));
            Assert.That(statistics.WeaponKills.Count, Is.EqualTo(1));
            Assert.That(statistics.WeaponKills[0].Key, Is.EqualTo(TestContent.Club));
            Assert.That(statistics.WeaponKills[0].Count, Is.EqualTo(2));
            Assert.That(statistics.Psychos, Is.EqualTo(2), "Schläger der Testwelt sind Cyberpsychos.");
        }

        [Test]
        public void DamageCountsOnlyLostHealth()
        {
            TestWorld world = RunWorlds.Room();
            RunStatistics statistics = world.Context.Run.Statistics;
            float before = world.Big.Health;
            world.Hit(world.Big, 10f);
            Assert.That(statistics.DamageTaken, Is.EqualTo(before - world.Big.Health).Within(0.001f));
            Npc npc = RunWorlds.AddNpc(world, TestContent.Dummy, world.Spot('2'));
            before = npc.Health;
            world.Hit(npc, 100000f, SourceSide.Brother, sourceId: world.Big.Id);
            Assert.That(statistics.DamageDealt, Is.EqualTo(before - npc.Health).Within(0.001f));
        }

        [Test]
        public void WalkedWayCountsButStandingAndTeleportingDoNot()
        {
            TestWorld world = RunWorlds.Room();
            world.Step(30);
            Assert.That(world.Context.Run.Statistics.DistancePx, Is.Zero);
            Vec2 start = world.Big.Pos;
            world.Step(30, Inputs.Walk(Vec2.Right));
            float walked = world.Context.Run.Statistics.DistancePx;
            Assert.That(walked, Is.EqualTo(Vec2.Distance(start, world.Big.Pos)).Within(1f));
            Assert.That(walked, Is.GreaterThan(0f));
        }

        [Test]
        public void SecretRoomCountsOnce()
        {
            ContentDb content = TestContent.Real;
            LevelDef level = content.Levels.All.First(candidate => candidate.Rooms.Any(room => room.Kind == RoomKind.Secret));
            GameSession session = GameSession.StartRun(content, new RunSetup(3, "tank", "runner", null, level.Floor, level.Id));
            TileRect tiles = level.Rooms.First(room => room.Kind == RoomKind.Secret).Tiles;
            Vec2 middle = new Vec2(tiles.X + tiles.Width / 2f, tiles.Y + tiles.Height / 2f) * session.Floor.Map.TileSize;
            for (int i = 0; i < 3; i++)
            {
                MotionService.Teleport(session.Floor.Players[0], middle);
                session.Step(default);
            }

            Assert.That(session.Run.Statistics.SecretRooms, Is.EqualTo(1));
        }

        [Test]
        public void ARelapseDoesNotCountTheSameSecretRoomAgain()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(3, "tank", "runner"));
            EnterSecretRoom(session);
            Assert.That(session.Run.Statistics.SecretRooms, Is.EqualTo(1));
            session.Context.Floor.Outcome = FloorOutcome.Setback;
            session.Step(default);
            Assert.That(session.Run.Floor, Is.EqualTo(1), "Der Rückfall führt auf dieselbe Ebene.");
            EnterSecretRoom(session);
            Assert.That(session.Run.Statistics.SecretRooms, Is.EqualTo(1), "Dieselbe Ebene noch einmal.");
            session.Context.Run.Stage++;
            EnterSecretRoom(session);
            Assert.That(session.Run.Statistics.SecretRooms, Is.EqualTo(2), "Eine andere Etage zählt für sich.");
            session.Context.Run.Stage--;

            session.Context.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
            string text = session.CreateSave().Text;
            Assert.That(SaveGame.TryRead(content, text, out SaveGame save, out ProblemList problems), Is.True, problems.Format());
            Assert.That(GameSession.Resume(content, save).Run.SecretPlaces.Count, Is.EqualTo(2));
            Assert.That(GameSession.Resume(content, save).CreateSave().Text, Is.EqualTo(text));

            string old = System.Text.RegularExpressions.Regex.Replace(text, "\"secretPlaces\": \\[.*?\\],\\s*", "",
                System.Text.RegularExpressions.RegexOptions.Singleline);
            Assert.That(old, Does.Not.Contain("secretPlaces"));
            Assert.That(SaveGame.TryRead(content, old, out save, out problems), Is.True, problems.Format());
            Assert.That(GameSession.Resume(content, save).Run.Statistics.SecretRooms, Is.EqualTo(2));
        }

        [Test]
        public void EveryChoiceOfMapsHasEnoughSecretRoomsForTheSecretEnding()
        {
            ContentDb content = TestContent.Real;
            Assert.That(content.Levels.All.All(level => level.Rooms.Any(room => room.Kind == RoomKind.Secret)), Is.True);
            int places = content.Floors.All.Sum(floor => floor.LastStage);
            Assert.That(content.Tuning.Endings.All.Max(ending => ending.MinSecretRooms), Is.LessThanOrEqualTo(places / 2));
        }

        private static void EnterSecretRoom(GameSession session)
        {
            TileRect tiles = session.Floor.Level.Rooms.First(room => room.Kind == RoomKind.Secret).Tiles;
            Vec2 middle = new Vec2(tiles.X + tiles.Width / 2f, tiles.Y + tiles.Height / 2f) * session.Floor.Map.TileSize;
            for (int i = 0; i < 3; i++)
            {
                MotionService.Teleport(session.Floor.Players[0], middle);
                session.Step(default);
            }
        }

        [Test]
        public void EveryCounterSurvivesSavingAndOldSavesStillLoad()
        {
            ContentDb content = TestContent.Real;
            GameSession session = GameSession.StartRun(content, new RunSetup(3, "tank", "runner"));
            session.Context.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
            RunStatistics statistics = session.Run.Statistics;
            statistics.Psychos = 2;
            statistics.ChipsUsed = 3;
            statistics.SpentCredits = 41;
            statistics.Implants = 5;
            statistics.DistancePx = 1234.5f;
            statistics.SecretRooms = 6;
            statistics.DamageDealt = 700.25f;
            statistics.DamageTaken = 80.5f;
            statistics.BossKillList.Add(new StatisticCount("krampus", 1));
            statistics.WeaponKillList.Add(new StatisticCount("eine_gestrichene_waffe", 9));
            string text = session.CreateSave().Text;
            Assert.That(SaveGame.TryRead(content, text, out SaveGame save, out ProblemList problems), Is.True, problems.Format());
            Assert.That(GameSession.Resume(content, save).CreateSave().Text, Is.EqualTo(text));

            string old = System.Text.RegularExpressions.Regex.Replace(text, ",\\s*\"psychos\".*?\"weaponKills\": \\[.*?\\]", "",
                System.Text.RegularExpressions.RegexOptions.Singleline);
            Assert.That(old, Does.Not.Contain("damageDealt"));
            Assert.That(SaveGame.TryRead(content, old, out save, out problems), Is.True, problems.Format());
        }

        [Test]
        public void PlayedTimeSurvivesStartingTheFloorAgain()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner"));
            for (int i = 0; i < 120; i++)
            {
                session.Step(default);
            }

            float played = session.Run.Statistics.PlaySeconds;
            Assert.That(played, Is.GreaterThan(1.9f));
            GameSession again = GameSession.Resume(TestContent.Real, session.CreateSave());
            Assert.That(again.Run.Statistics.PlaySeconds, Is.EqualTo(played));
            Assert.That(again.Floor.Time, Is.Zero);
        }

        private static void Kill(TestWorld world, Npc npc, string weapon)
        {
            DamageService.Apply(world.Context, npc, new HitRequest
            {
                Damage = 100000f, Side = SourceSide.Brother, SourceId = world.Big.Id, Pos = npc.Pos,
                Weapon = world.Context.Content.Weapons[weapon]
            });
            world.StepUntil(() => npc.Removed, 2f);
        }
    }
}
