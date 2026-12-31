using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Fahrbahnen, Durchfahrt einer Streife und das Bremsen vor einem Bruder auf echten Karten.</summary>
    public sealed class TrafficTests
    {
        [Test]
        public void StreetFloorsHaveLanesOnStreetTiles([Values(2, 3, 4, 5, 7, 8)] int floor)
        {
            FloorState state = StreetWorlds.Start(floor).Floor;
            Assert.That(state.Traffic.Lanes, Is.Not.Empty);
            foreach (StreetLane lane in state.Traffic.Lanes)
            {
                Assert.That(lane.End - lane.Start, Is.GreaterThanOrEqualTo(12 * state.Map.TileSize));
                Assert.That(state.Map.At(lane.At((lane.Start + lane.End) / 2f)).Id, Is.EqualTo("street"));
            }
        }

        [Test]
        public void APatrolDrivesThroughWithOneSirenAndNeverPassesABrother()
        {
            GameSession session = StreetWorlds.Start(3);
            FloorContext c = session.Context;
            Assert.That(Traffic.TryStartPatrol(c, c.Floor.Stations.Incident), Is.True);
            Vehicle car = c.Floor.Traffic.Vehicles[0];
            StreetLane lane = car.Lane;
            Vec2 inTheWay = lane.At((lane.Start + lane.End) / 2f, car.Side);
            StreetWorlds.MoveBrothers(session, inTheWay);
            int sirens = 0;
            float fastest = 0f;
            StreetWorlds.Run(session, 30f, () =>
            {
                sirens += session.Context.Events.Count(happened => happened.Kind == SimEventKind.Sound && happened.Key == "siren_far");
                fastest = System.Math.Max(fastest, car.SpeedPxPerSecond);
            });
            Assert.That(sirens, Is.EqualTo(1));
            Assert.That(fastest, Is.InRange(100f, c.Tuning.Wanted.VehicleSpeedPxPerSecond));
            Assert.That(car.SpeedPxPerSecond, Is.LessThan(1f), "Es wartet, bis der Bruder zur Seite geht.");
            Assert.That(Vec2.Distance(car.Position, inTheWay), Is.InRange(100f, 175f));

            StreetWorlds.MoveBrothers(session, c.Floor.Level.BigStart);
            StreetWorlds.Run(session, 60f);
            Assert.That(c.Floor.Traffic.Vehicles, Is.Empty);
        }

        [Test]
        public void PatrolsAreOneOfTheIncidents()
        {
            GameSession session = StreetWorlds.Start(3);
            FloorContext c = session.Context;
            IncidentState incident = c.Floor.Stations.Incident;
            c.Floor.Gangs.War.IsPlanned = false;
            incident.NextLeft = 0f;
            incident.CalmSeconds = c.Tuning.Economy.Incidents.CalmSeconds;
            incident.RecentList.AddRange(new[]
            {
                IncidentKind.Shakedown, IncidentKind.Delivery, IncidentKind.Quarrel, IncidentKind.Santa, IncidentKind.Carol,
                IncidentKind.Fire, IncidentKind.Medics
            });
            StreetWorlds.Run(session, 0.1f);
            Assert.That(incident.Recent.Last(), Is.EqualTo(IncidentKind.Patrol));
            Assert.That(c.Floor.Traffic.Vehicles, Has.Count.EqualTo(1));
        }

        [Test]
        public void AColumnStopsBehindEachOther()
        {
            GameSession session = StreetWorlds.Start(3);
            FloorContext c = session.Context;
            StreetLane lane = c.Floor.Traffic.Lanes[0];
            var cars = new System.Collections.Generic.List<int>();
            Assert.That(Traffic.TrySendColumn(c, lane.At((lane.Start + lane.End) / 2f), 100f, 4, cars), Is.True);
            Assert.That(cars, Has.Count.EqualTo(2));
            StreetWorlds.Run(session, 10f, () =>
            {
                foreach (Vehicle car in c.Floor.Traffic.Vehicles)
                {
                    car.WaitLeft = car.Stage == VehicleStage.Stopped ? 5f : 0f;
                }
            });
            Assert.That(c.Floor.Traffic.Vehicles.All(car => car.Stage == VehicleStage.Stopped), Is.True);
            float gap = Vec2.Distance(c.Floor.Traffic.Vehicles[0].Position, c.Floor.Traffic.Vehicles[1].Position);
            Assert.That(gap, Is.InRange(105f, 145f));
        }
    }
}
