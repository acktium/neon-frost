using System;
using System.Collections.Generic;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt nach dem Bandenkrieg die Polizei kommen: zwei Wagen hintereinander, ohne Straße zu Fuß. Sie sucht nicht die
    /// Brüder, sieht sich um und fährt wieder. Werden die Brüder währenddessen gesucht, übernimmt die gewöhnliche Fahndung.
    /// </summary>
    internal static class GangWarPolice
    {
        private const string Officer = "cop";

        // Aussteigen neben dem Wagen, umsehen rund um den Ort, einsteigen in dieser Nähe.
        private const float DoorSidePx = 46f;
        private const float DoorAlongPx = 40f;
        private const float LookAroundPx = 90f;
        private const float BoardPx = 70f;
        private const float BodyPx = 20f;

        private static void Call(FloorContext c, GangWarState war)
        {
            GangTuning tuning = c.Tuning.Gangs;
            WantedTuning wanted = c.Tuning.Wanted;
            if (c.Run.Wanted.Stars > 0 || Traffic.TrySendColumn(c, war.Site, tuning.PoliceStreetPx, tuning.PoliceCount, war.CarList)
                || !SpawnSpots.TryFind(c, war.Site, wanted.PatrolEntryMinPx, wanted.PatrolEntryMaxPx, wanted.PatrolBrotherMinPx,
                    out Vec2 entry, hidden: war.Seconds < c.Tuning.Gangs.PoliceChoosySeconds))
            {
                return;
            }

            for (int i = 0; i < tuning.PoliceCount && i < tuning.PoliceOnFootMax; i++)
            {
                Enlist(c, war, SpawnSpots.Beside(c, entry, i));
            }
        }

        public static void Step(FloorContext c, GangWarState war, IncidentState incident)
        {
            GangTuning tuning = c.Tuning.Gangs;
            war.OfficerList.RemoveAll(id => c.Floor.FindNpc(id)?.IsStanding != true);
            bool isCalled = war.CarList.Count > 0 || war.OfficerList.Count > 0 || war.ArrivedSeconds > 0f;
            war.RetryLeft -= c.Dt;
            if (!isCalled && war.RetryLeft <= 0f)
            {
                war.RetryLeft = c.Tuning.Gangs.PoliceRetrySeconds;
                Call(c, war);
            }

            war.ArrivedSeconds += war.OfficerList.Count > 0 ? c.Dt : 0f;
            if (!war.IsRecalled && war.ArrivedSeconds >= tuning.PoliceStaySeconds)
            {
                Recall(c, war);
            }

            if (war.IsRecalled)
            {
                GetIn(c, war);
            }

            // Zuletzt: Wer eben ausstieg, steht erst nach diesem Schritt in der Liste der Figuren.
            GetOut(c, war);
            bool isNobodyComing = isCalled && war.OfficerList.Count == 0 && !IsAnyCarComing(c, war);
            if (c.Run.Wanted.Stars > 0 || isNobodyComing || war.ArrivedSeconds > tuning.PoliceStaySeconds + tuning.PoliceLeaveSeconds
                || war.Seconds > tuning.PoliceArrivalMaxSeconds + tuning.PoliceStaySeconds + tuning.PoliceLeaveSeconds)
            {
                Release(c, war);
                incident.MemberList.AddRange(war.OfficerList);
                war.Phase = GangWarPhase.Over;
                WorldIncidents.End(incident);
            }
        }

        private static void GetOut(FloorContext c, GangWarState war)
        {
            foreach (int id in war.CarList)
            {
                Vehicle car = c.Floor.Traffic.Find(id);
                if (car == null || car.Stage != VehicleStage.Stopped || car.PassengerCount == 0)
                {
                    continue;
                }

                var across = new Vec2(car.Heading.Y, car.Heading.X);
                for (int i = 0; i < car.PassengerCount; i++)
                {
                    Vec2 door = car.Position + across * (i % 2 == 0 ? DoorSidePx : -DoorSidePx)
                        + car.Heading * c.World.Range(-DoorAlongPx, DoorAlongPx);
                    Enlist(c, war, FreeSpot.Near(c.Floor, door, BodyPx));
                }

                car.PassengerCount = 0;
                car.IsHeld = true;
            }
        }

        // Ihr Platz ist der Ort des Kriegs. Sie suchen dort: Wer sucht, den räumt AlarmPatrol nicht als überzählig ab.
        private static void Enlist(FloorContext c, GangWarState war, Vec2 spot)
        {
            Npc npc = Spawner.Spawn(c, Officer, new NpcOrigin(spot));
            var around = new Vec2(c.World.Range(-LookAroundPx, LookAroundPx), c.World.Range(-LookAroundPx, LookAroundPx));
            npc.Origin = new NpcOrigin(FreeSpot.Near(c.Floor, war.Site + around, BodyPx));
            SearchMoves.Begin(c, npc, npc.Origin.Home, c.Tuning.Gangs.PoliceStaySeconds);
            if (war.OfficerList.Count == 0)
            {
                Barks.TrySay(c, npc, "barks.cop_calm");
            }

            war.OfficerList.Add(npc.Id);
        }

        private static void Recall(FloorContext c, GangWarState war)
        {
            war.IsRecalled = true;
            for (int i = 0; i < war.OfficerList.Count; i++)
            {
                Npc npc = c.Floor.FindNpc(war.OfficerList[i]);
                Vehicle car = NearestCar(c, war, npc.Pos);
                if (i == 0)
                {
                    Barks.TrySay(c, npc, Barks.PoliceLeaves);
                }

                if (car != null)
                {
                    var across = new Vec2(car.Heading.Y, car.Heading.X);
                    float side = Vec2.Dot(npc.Pos - car.Position, across) >= 0f ? DoorSidePx : -DoorSidePx;
                    npc.Origin = new NpcOrigin(FreeSpot.Near(c.Floor, car.Position + across * side, BodyPx));
                    npc.Brain.ThinkLeft = 0f;
                    npc.Brain.Mood = npc.Brain.Mood == NpcMood.Search ? NpcMood.Calm : npc.Brain.Mood;
                }
            }
        }

        private static void GetIn(FloorContext c, GangWarState war)
        {
            foreach (int id in war.OfficerList)
            {
                Npc npc = c.Floor.FindNpc(id);
                Vehicle car = NearestCar(c, war, npc.Pos);
                if (car != null && npc.Brain.Mood == NpcMood.Calm && Vec2.Distance(npc.Pos, car.Position) < BoardPx)
                {
                    npc.Removed = true;
                }
            }
        }

        private static Vehicle NearestCar(FloorContext c, GangWarState war, Vec2 pos)
        {
            Vehicle best = null;
            foreach (int id in war.CarList)
            {
                Vehicle car = c.Floor.Traffic.Find(id);
                if (car != null && car.IsHeld
                    && (best == null || Vec2.Distance(car.Position, pos) < Vec2.Distance(best.Position, pos)))
                {
                    best = car;
                }
            }

            return best;
        }

        private static bool IsAnyCarComing(FloorContext c, GangWarState war)
        {
            foreach (int id in war.CarList)
            {
                if (c.Floor.Traffic.Find(id) is Vehicle car && car.PassengerCount > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Release(FloorContext c, GangWarState war)
        {
            foreach (int id in war.CarList)
            {
                if (c.Floor.Traffic.Find(id) is Vehicle car)
                {
                    car.IsHeld = false;
                    car.PassengerCount = 0;
                }
            }
        }
    }
}
