using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft jede Sperre, die einen Vorfall aufhält, einzeln: Alle anderen Bedingungen sind dabei erfüllt.</summary>
    public sealed class IncidentLockTests
    {
        [Test]
        public void WithoutALockAnIncidentStarts()
        {
            GameSession session = Ready(1);
            session.Step(default);
            Assert.That(session.Floor.Stations.Incident.Count, Is.EqualTo(1));
        }

        [Test]
        public void ItMustHaveBeenQuietLongEnough()
        {
            GameSession session = Ready(1);
            IncidentState incident = session.Floor.Stations.Incident;
            float calm = session.Context.Tuning.Economy.Incidents.CalmSeconds;
            Assert.That(calm, Is.EqualTo(35f));
            incident.CalmSeconds = calm - 1f;
            session.Step(default);
            Assert.That(incident.Count, Is.Zero);
            Assert.That(incident.NextLeft, Is.EqualTo(session.Context.Tuning.Economy.Incidents.RetrySeconds));
        }

        [Test]
        public void ABrotherInTheBarIsLeftInPeace()
        {
            GameSession session = Ready(1);
            LevelRoom bar = null;
            foreach (LevelDef level in TestContent.Real.Levels.All)
            {
                foreach (LevelRoom room in level.Rooms)
                {
                    if (bar == null && room.Kind == RoomKind.Bar && level.Floor == 1)
                    {
                        bar = room;
                        session = Ready(1, level.Id);
                    }
                }
            }

            Assert.That(bar, Is.Not.Null);
            var middle = new Vec2(bar.Tiles.X + bar.Tiles.Width * 0.5f, bar.Tiles.Y + bar.Tiles.Height * 0.5f);
            MotionService.Teleport(session.Floor.PlayerList[1], middle * Sim.TilePx);
            ClearCrowd(session);
            Assert.That(WorldEventSystem.CanStart(session.Context, session.Floor.Stations.Incident), Is.False);
            session.Step(default);
            Assert.That(session.Floor.Stations.Incident.Count, Is.Zero);
        }

        [TestCase(6)]
        [TestCase(10)]
        public void NothingStartsOnABossFloor(int floor)
        {
            GameSession session = Ready(floor);
            session.Step(default);
            Assert.That(session.Floor.Stations.Incident.Count, Is.Zero);
        }

        [Test]
        public void NothingStartsWhileEveryoneIsInTheTower()
        {
            GameSession session = Ready(9);
            foreach (Player player in session.Floor.PlayerList)
            {
                MotionService.Teleport(player, session.Floor.Elevator.Pos);
            }

            ClearCrowd(session);
            Assert.That(WorldEventSystem.CanStart(session.Context, session.Floor.Stations.Incident), Is.False);
            session.Step(default);
            Assert.That(session.Floor.Stations.Incident.Count, Is.Zero);
        }

        [Test]
        public void NothingStartsWhereItIsAlreadyCrowded()
        {
            GameSession session = Ready(1);
            FloorContext c = session.Context;
            int max = c.Tuning.Economy.Incidents.MaxActiveNpcs;
            for (int i = 0; i <= max; i++)
            {
                Spawner.Spawn(c, "civilian", new NpcOrigin(session.Floor.PlayerList[0].Pos));
            }

            session.Floor.NpcList.AddRange(session.Floor.NewNpcs);
            session.Floor.NewNpcs.Clear();
            Assert.That(WorldEventSystem.CanStart(c, session.Floor.Stations.Incident), Is.False);
            session.Floor.NpcList.RemoveAt(session.Floor.NpcList.Count - 1);
            Assert.That(WorldEventSystem.CanStart(c, session.Floor.Stations.Incident), Is.True);
        }

        [Test]
        public void NothingStartsDuringAnOutbreak()
        {
            GameSession session = Ready(1);
            session.Floor.Outbreak.IsActive = true;
            Assert.That(WorldEventSystem.CanStart(session.Context, session.Floor.Stations.Incident), Is.False);
        }

        [Test]
        public void WithoutAPlaceItWaitsLonger()
        {
            GameSession session = Ready(1);
            FloorContext c = session.Context;
            IncidentTuning tuning = c.Tuning.Economy.Incidents;

            // Nicht lange her sind alle Arten: Dann bleibt keine zur Wahl.
            session.Floor.Stations.Incident.RecentList.AddRange(new[]
            {
                IncidentKind.Shakedown, IncidentKind.Delivery, IncidentKind.Quarrel, IncidentKind.Patrol, IncidentKind.Santa,
                IncidentKind.Carol, IncidentKind.Fire, IncidentKind.Medics
            });
            WorldEventSystem.Step(c);
            Assert.That(session.Floor.Stations.Incident.NextLeft, Is.EqualTo(tuning.NoPlaceSeconds));
        }

        /// <summary>Eine Ebene, auf der im nächsten Schritt ein Vorfall fällig ist und niemand sonst in der Nähe steht.</summary>
        private static GameSession Ready(int floor, string level = "")
        {
            GameSession session = GameSession.StartRun(TestContent.Real,
                new RunSetup(3, "tank", "runner", startFloor: floor, level: level));
            IncidentState incident = session.Floor.Stations.Incident;
            incident.NextLeft = 0f;
            incident.CalmSeconds = 1000f;
            ClearCrowd(session);
            return session;
        }

        private static void ClearCrowd(GameSession session)
        {
            session.Floor.NpcList.RemoveAll(npc => !npc.IsBoss && Activity.IsNearBrothers(session.Context, npc.Pos));
        }
    }
}
