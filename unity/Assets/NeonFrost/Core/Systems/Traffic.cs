using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Bewegt Fahrzeuge auf ihren Bahnen: anfahren, bremsen, halten, wegfahren. Vor einem Bruder bleibt jedes stehen; keines
    /// fährt jemanden an. WorldEventSystem ruft es in jedem Schritt.
    /// </summary>
    internal static class Traffic
    {
        public const string PoliceCar = "police";

        // Sie kommen und verschwinden so weit hinter dem Ende der Bahn und halten nicht näher an deren Enden.
        private const float BeyondEndPx = 80f;
        private const float StopMarginPx = 60f;

        // Seitlicher Abstand von der Bahnmitte, in Kacheln: Rechtsverkehr.
        private const float SideTiles = 0.55f;

        // Zur Wahl stehen rechts, Mitte und links; so viel Platz braucht der Wagen nach jeder Seite.
        private const int SideChoices = 3;
        private const float HalfWidthPx = 20f;

        // Vor dem Halt wird es langsamer: Mindesttempo und Tempo je Pixel Restweg.
        private const float RollInSpeed = 40f;
        private const float RollInPerPx = 1.6f;
        private const float StopReachedPx = 4f;

        // Steht jemand im Weg, steigen die Leute eben hier aus, wenn das Ziel nicht mehr weiter weg ist.
        private const float BlockedReachPx = 400f;

        // Bremsraum neben dem Wagen; hinten zählt nur seine eigene Länge.
        private const float BrakeBehindPx = -64f;
        private const float BrakeSidePx = 46f;

        // Ausweichen vor dem Wagen: ab wann, und wie schnell im Verhältnis zu seinem Tempo.
        private const float SideStepAheadPx = 36f;
        private const float SideStepShare = 1.4f;

        // Abstand in der Kolonne: beim Aufstellen, ab wann er zählt, wo der Hintere steht und wie weich er bremst.
        private const float ColumnGapPx = 132f;
        private const float FollowPx = 124f;
        private const float FollowStopPx = 108f;
        private const float FollowSpeedPerPx = 6f;

        private const string SirenSound = "siren_far";

        // Ab dieser Nähe zu einem Bruder heult die Sirene, mit diesem Faktor auf ihre Lautstärke.
        private const float SirenPx = 700f;
        private const float SirenLevel = 0.94f;

        // Ein Wagen, der nicht mehr wegkommt, verschwindet, wenn niemand in der Nähe ist, spätestens nach der längeren Zeit.
        private const float ForgottenPx = 760f;

        public static void Step(FloorContext c)
        {
            List<Vehicle> vehicles = c.Floor.Traffic.VehicleList;
            foreach (Vehicle vehicle in vehicles)
            {
                vehicle.AgeSeconds += c.Dt;
                vehicle.PrevAlong = vehicle.Along;
                if (vehicle.Stage == VehicleStage.Stopped)
                {
                    Wait(c, vehicle);
                }
                else
                {
                    Drive(c, vehicle);
                }

                Howl(c, vehicle);
            }

            for (int i = vehicles.Count - 1; i >= 0; i--)
            {
                if (IsGone(c, vehicles[i]))
                {
                    vehicles.RemoveAt(i);
                }
            }
        }

        /// <summary>Lässt einen Streifenwagen bei einem Bruder durchfahren; falsch, wenn es keine Straße gibt.</summary>
        public static bool TryStartPatrol(FloorContext c, IncidentState incident)
        {
            Vec2 pos = c.World.Pick(c.Floor.PlayerList).Pos;
            StreetLane lane = LaneNear(c.Floor, pos, float.MaxValue);
            if (lane == null || c.Floor.Traffic.VehicleList.Count >= c.Tuning.Wanted.VehicleMaxCount)
            {
                return false;
            }

            int direction = c.World.Chance(c.Tuning.Wanted.VehicleNearerEndChance) ? FromNearerEnd(lane, pos) : -FromNearerEnd(lane, pos);
            Send(c, lane, direction, direction > 0 ? lane.Start - BeyondEndPx : lane.End + BeyondEndPx);
            WorldIncidents.Remember(c, incident, IncidentKind.Patrol);
            c.Notice("run.patrol");
            return true;
        }

        /// <summary>Schickt Streifenwagen hintereinander zu einem Ort; ihre Kennungen kommen in cars. Falsch ohne Straße.</summary>
        public static bool TrySendColumn(FloorContext c, Vec2 pos, float reachPx, int passengers, List<int> cars)
        {
            // So viele sitzen in einem Wagen.
            const int Seats = 2;
            StreetLane lane = LaneNear(c.Floor, pos, reachPx);
            if (lane == null)
            {
                return false;
            }

            int direction = FromNearerEnd(lane, pos);
            float stop = MathUtil.Clamp(lane.AlongOf(pos), lane.Start + StopMarginPx, lane.End - StopMarginPx);
            float entry = direction > 0 ? lane.Start - BeyondEndPx : lane.End + BeyondEndPx;
            float longest = c.Tuning.Wanted.VehicleSpeedPxPerSecond * c.Tuning.Wanted.VehicleColumnRunSeconds;
            entry = stop - direction * MathF.Min(MathF.Abs(stop - entry), longest);
            for (int i = 0; passengers > 0 && c.Floor.Traffic.VehicleList.Count < c.Tuning.Wanted.VehicleMaxCount; i++)
            {
                float behind = direction * i * ColumnGapPx;
                Vehicle car = Send(c, lane, direction, entry - behind);
                car.Stops = true;
                car.StopAlong = stop - behind;
                car.PassengerCount = System.Math.Min(Seats, passengers);
                passengers -= Seats;
                cars.Add(car.Id);
            }

            return cars.Count > 0;
        }

        private static Vehicle Send(FloorContext c, StreetLane lane, int direction, float along)
        {
            var vehicle = new Vehicle(c.Floor.NextId(), PoliceCar, lane, direction, along, FreestSide(c, lane, direction));
            c.Floor.Traffic.VehicleList.Add(vehicle);
            return vehicle;
        }

        // Am Rand parken Autos: Gefahren wird rechts, sonst dort, wo am wenigsten im Weg steht.
        private static float FreestSide(FloorContext c, StreetLane lane, int direction)
        {
            float right = direction * SideTiles * c.Map.TileSize * (lane.IsHorizontal ? 1f : -1f);
            float best = right;
            int fewest = int.MaxValue;
            for (int i = 0; i < SideChoices; i++)
            {
                float side = right * (1f - i);
                int blocked = 0;
                for (float along = lane.Start; along < lane.End; along += c.Map.TileSize * 0.5f)
                {
                    blocked += Collision.IsFree(c.Floor, lane.At(along, side), HalfWidthPx) ? 0 : 1;
                }

                if (blocked < fewest)
                {
                    fewest = blocked;
                    best = side;
                }
            }

            return best;
        }

        private static StreetLane LaneNear(FloorState floor, Vec2 pos, float reachPx)
        {
            StreetLane best = null;
            float nearest = reachPx;
            foreach (StreetLane lane in floor.Traffic.LaneList)
            {
                float along = lane.AlongOf(pos);
                float across = lane.IsHorizontal ? pos.Y : pos.X;
                float distance = MathF.Abs(across - lane.Center) + MathF.Max(0f, MathF.Max(lane.Start - along, along - lane.End));
                if (distance < nearest)
                {
                    best = lane;
                    nearest = distance;
                }
            }

            return best;
        }

        private static int FromNearerEnd(StreetLane lane, Vec2 pos)
        {
            float along = lane.AlongOf(pos);
            return MathF.Abs(along - lane.Start) < MathF.Abs(along - lane.End) ? 1 : -1;
        }

        private static void Wait(FloorContext c, Vehicle vehicle)
        {
            vehicle.WaitLeft = MathF.Max(0f, vehicle.WaitLeft - c.Dt);
            if (vehicle.WaitLeft <= 0f && !vehicle.IsHeld)
            {
                vehicle.Stage = VehicleStage.Leaving;
            }
        }

        private static void Drive(FloorContext c, Vehicle vehicle)
        {
            WantedTuning tuning = c.Tuning.Wanted;
            bool isArriving = vehicle.Stage == VehicleStage.Arriving;
            float wanted = isArriving ? tuning.VehicleSpeedPxPerSecond : tuning.VehicleLeaveSpeedPxPerSecond;
            if (isArriving && vehicle.Stops)
            {
                float left = (vehicle.StopAlong - vehicle.Along) * vehicle.Direction;
                if (left <= StopReachedPx || left < BlockedReachPx && vehicle.BlockedSeconds > tuning.VehicleBlockedSeconds)
                {
                    vehicle.Stage = VehicleStage.Stopped;
                    vehicle.SpeedPxPerSecond = 0f;
                    vehicle.WaitLeft = tuning.VehicleWaitSeconds;
                    return;
                }

                wanted = MathF.Min(wanted, RollInSpeed + left * RollInPerPx);
            }

            wanted = IsBrotherInTheWay(c, vehicle) ? 0f : MathF.Min(wanted, FollowSpeed(c.Floor, vehicle));
            vehicle.BlockedSeconds = wanted <= 0f ? vehicle.BlockedSeconds + c.Dt : 0f;
            float change = MathUtil.Clamp(wanted - vehicle.SpeedPxPerSecond, -tuning.VehicleBrakePxPerSecond * c.Dt,
                tuning.VehicleAccelerationPxPerSecond * c.Dt);
            vehicle.SpeedPxPerSecond += change;
            vehicle.Along += vehicle.Direction * vehicle.SpeedPxPerSecond * c.Dt;
            ClearTheWay(c, vehicle);
        }

        // Wer im Weg steht, springt zur Seite: Kein Auto überfährt jemanden, und keines bleibt an einem Passanten hängen.
        private static void ClearTheWay(FloorContext c, Vehicle vehicle)
        {
            float stepPx = vehicle.SpeedPxPerSecond * SideStepShare * c.Dt;
            foreach (Npc npc in c.Floor.NpcList)
            {
                Vec2 way = npc.IsStanding && !npc.IsFlying
                    ? VehicleBody.SideStep(vehicle, npc.Pos, npc.Radius, SideStepAheadPx) : Vec2.Zero;
                if (stepPx > 0f && way != Vec2.Zero)
                {
                    MotionService.Move(c, npc, way * stepPx);
                }
            }
        }

        private static bool IsBrotherInTheWay(FloorContext c, Vehicle vehicle)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                Vec2 offset = player.Pos - vehicle.Position;
                float ahead = Vec2.Dot(offset, vehicle.Heading);
                float side = MathF.Abs(Vec2.Cross(offset, vehicle.Heading));
                if (ahead > BrakeBehindPx && ahead < c.Tuning.Wanted.VehicleBrakeAheadPx && side < BrakeSidePx)
                {
                    return true;
                }
            }

            return false;
        }

        // Höchstes Tempo hinter dem Wagen davor.
        private static float FollowSpeed(FloorState floor, Vehicle vehicle)
        {
            float speed = float.MaxValue;
            foreach (Vehicle other in floor.Traffic.VehicleList)
            {
                float gap = (other.Along - vehicle.Along) * vehicle.Direction;
                if (other.Lane == vehicle.Lane && other.Direction == vehicle.Direction && gap > 0f && gap < FollowPx)
                {
                    speed = MathF.Min(speed, MathF.Max(0f, (gap - FollowStopPx) * FollowSpeedPerPx));
                }
            }

            return speed;
        }

        private static void Howl(FloorContext c, Vehicle vehicle)
        {
            if (!vehicle.HasHowled && WorldIncidents.DistanceToBrothers(c, vehicle.Position) < SirenPx)
            {
                vehicle.HasHowled = true;
                c.Emit(new SimEvent(SimEventKind.Sound, 0, pos: vehicle.Position, amount: SirenLevel, key: SirenSound));
            }
        }

        private static bool IsGone(FloorContext c, Vehicle vehicle)
        {
            float end = vehicle.Direction > 0 ? vehicle.Lane.End + BeyondEndPx : vehicle.Lane.Start - BeyondEndPx;
            return (end - vehicle.Along) * vehicle.Direction <= 0f || vehicle.AgeSeconds > c.Tuning.Wanted.VehicleLongestSeconds
                || vehicle.AgeSeconds > c.Tuning.Wanted.VehicleForgottenSeconds
                    && WorldIncidents.DistanceToBrothers(c, vehicle.Position) > ForgottenPx;
        }
    }
}
