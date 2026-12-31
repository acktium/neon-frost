using System.Collections.Generic;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Regeln der einzelnen Vorfälle: wie sie beginnen, wann sie enden und was sie den Brüdern bringen. Wer davon nichts wissen
    /// will, geht einfach weiter; nur das Schutzgeld kostet dann etwas, und auch nur, wenn sie danebenstanden.
    /// </summary>
    internal static class WorldIncidents
    {
        // Aufstellung der Beteiligten: geprüfte Plätze, Körperplatz und Abstand zur Seite.
        private const int Attempts = 24;
        private const float ActorRadiusPx = 16f;
        private const float SideGapPx = 110f;

        /// <summary>Beginnt diesen Vorfall; falsch, wenn es dafür gerade keinen Ort gibt.</summary>
        public static bool TryStart(FloorContext c, IncidentState incident, IncidentKind kind)
        {
            switch (kind)
            {
                case IncidentKind.Shakedown:
                    return TryStartShakedown(c, incident);
                case IncidentKind.Delivery:
                    return TryDeliver(c, incident);
                case IncidentKind.Quarrel:
                    return TryStartQuarrel(c, incident);
                default:
                    return false;
            }
        }

        /// <summary>Führt den laufenden Vorfall einen Schritt weiter.</summary>
        public static void Step(FloorContext c, IncidentState incident)
        {
            incident.WithdrawLeft -= c.Dt;
            if (incident.Kind == IncidentKind.Shakedown)
            {
                StepShakedown(c, incident);
            }
            else
            {
                incident.Left -= c.Dt;
            }

            if (incident.IsRunning && (incident.Left <= 0f || incident.WithdrawLeft <= 0f || CountStanding(c, incident) == 0))
            {
                End(incident);
            }
        }

        /// <summary>Übrige Beteiligte verschwinden erst, wenn kein Bruder sie dabei sehen kann.</summary>
        public static void LetLeave(FloorContext c, IncidentState incident)
        {
            for (int i = incident.LeavingList.Count - 1; i >= 0; i--)
            {
                Npc npc = c.Floor.FindNpc(incident.LeavingList[i]);
                if (npc == null)
                {
                    incident.LeavingList.RemoveAt(i);
                }
                else if (npc.IsStanding && DistanceToBrothers(c, npc.Pos) > c.Tuning.Economy.Incidents.LeaveDistancePx)
                {
                    AttackDirector.CancelAll(c, npc.Id);
                    npc.Removed = true;
                    incident.LeavingList.RemoveAt(i);
                }
            }
        }

        private static bool TryStartShakedown(FloorContext c, IncidentState incident)
        {
            IncidentTuning tuning = c.Tuning.Economy.Incidents;
            foreach (Station station in c.Floor.Stations.StationList)
            {
                Npc victim = c.Floor.FindNpc(station.NpcId);
                if (station.Level.Kind != StationKind.Shop || victim == null || !victim.IsStanding || station.IsClosed
                    || DistanceToBrothers(c, victim.Pos) < tuning.DistanceMinPx || DistanceToBrothers(c, victim.Pos) > tuning.DistanceMaxPx
                    || !TryPlace(c, tuning.Gangster, victim.Pos, tuning.FightersPerSide, incident.MemberList))
                {
                    continue;
                }

                incident.VictimId = victim.Id;
                Begin(c, incident, IncidentKind.Shakedown, victim.Pos, tuning.ShakedownSeconds);
                c.Notice("run.shakedown", importance: 2);
                return true;
            }

            return false;
        }

        // Die Uhr läuft nur, solange ein Bruder nah genug ist, um einzugreifen.
        private static void StepShakedown(FloorContext c, IncidentState incident)
        {
            Npc victim = c.Floor.FindNpc(incident.VictimId);
            if (victim == null || !victim.IsStanding)
            {
                End(incident);
                return;
            }

            if (CountStanding(c, incident) == 0)
            {
                c.Floor.Stations.PriceFactor = c.Tuning.Economy.SavedShopFactor;
                c.Notice("run.shakedown_saved", importance: 2);
                End(incident);
                return;
            }

            if (DistanceToBrothers(c, victim.Pos) > c.Tuning.Economy.Incidents.ShakedownRangePx)
            {
                return;
            }

            incident.HasSpoken = incident.HasSpoken || TrySpeak(c, incident);
            incident.Left -= c.Dt;
            if (incident.Left <= 0f)
            {
                c.Floor.Stations.PriceFactor = c.Tuning.Economy.LostShopFactor;
                c.Notice("run.shakedown_lost", importance: 2);
                End(incident);
            }
        }

        private static bool TrySpeak(FloorContext c, IncidentState incident)
        {
            foreach (int id in incident.MemberList)
            {
                if (c.Floor.FindNpc(id) is Npc npc && npc.IsStanding)
                {
                    return Barks.TrySay(c, npc, "barks.shakedown");
                }
            }

            return false;
        }

        // Die Fracht liegt einfach da; der Vorfall ist damit schon vorbei.
        private static bool TryDeliver(FloorContext c, IncidentState incident)
        {
            IncidentTuning tuning = c.Tuning.Economy.Incidents;
            Player brother = c.World.Pick(c.Floor.PlayerList);
            for (int i = 0; i < Attempts; i++)
            {
                Vec2 pos = brother.Pos + RandomOffset(c, tuning.DeliveryMinPx, tuning.DeliveryMaxPx);
                if (!WeatherLightning.IsOpenSky(c.Floor, pos) || !Collision.IsFree(c.Floor, pos, ActorRadiusPx)
                    || !LineOfSight.IsClear(c.Floor, brother.Pos, pos)
                    || LootRolls.DropFree(c, c.World.Pick(tuning.DeliveryItems), pos) == null)
                {
                    continue;
                }

                if (c.World.Chance(tuning.DeliveryWeaponChance) && LootRolls.PickGun(c, c.World, 1) is Defs.WeaponDef gun)
                {
                    LootService.Drop(c, gun.Id, pos);
                }

                Remember(c, incident, IncidentKind.Delivery);
                c.Notice("run.delivery");
                return true;
            }

            return false;
        }

        private static bool TryStartQuarrel(FloorContext c, IncidentState incident)
        {
            IncidentTuning tuning = c.Tuning.Economy.Incidents;
            for (int i = 0; i < Attempts; i++)
            {
                Vec2 pos = c.World.Pick(c.Floor.PlayerList).Pos + RandomOffset(c, tuning.DistanceMinPx, tuning.DistanceMaxPx);
                Vec2 other = pos + new Vec2(SideGapPx, 0f);
                if (!WeatherLightning.IsOpenSky(c.Floor, pos) || !WeatherLightning.IsOpenSky(c.Floor, other)
                    || DistanceToBrothers(c, pos) < tuning.DistanceMinPx || !LineOfSight.IsClear(c.Floor, pos, other))
                {
                    continue;
                }

                if (TryPlace(c, tuning.Gangster, pos, tuning.FightersPerSide, incident.MemberList)
                    && TryPlace(c, tuning.Officer, other, tuning.FightersPerSide, incident.MemberList))
                {
                    Begin(c, incident, IncidentKind.Quarrel, pos, tuning.QuarrelSeconds);
                    c.Notice("run.quarrel");
                    return true;
                }

                // Nur eine Seite hatte Platz: Sie bleibt nicht allein stehen.
                Dismiss(c, incident);
            }

            return false;
        }

        internal static void Begin(FloorContext c, IncidentState incident, IncidentKind kind, Vec2 pos, float seconds)
        {
            incident.Kind = kind;
            incident.Center = pos;
            incident.HasSpoken = false;
            incident.Left = seconds;
            incident.WithdrawLeft = c.Tuning.Economy.Incidents.WithdrawSeconds;
            Remember(c, incident, kind);
        }

        internal static void Remember(FloorContext c, IncidentState incident, IncidentKind kind)
        {
            incident.Count++;
            incident.RecentList.Add(kind);
            while (incident.RecentList.Count > c.Tuning.Economy.Incidents.RememberedKinds)
            {
                incident.RecentList.RemoveAt(0);
            }
        }

        internal static void End(IncidentState incident)
        {
            incident.LeavingList.AddRange(incident.MemberList);
            incident.MemberList.Clear();
            incident.Kind = IncidentKind.None;
            incident.VictimId = 0;
            incident.Left = 0f;
            incident.WithdrawLeft = 0f;
        }

        private static void Dismiss(FloorContext c, IncidentState incident)
        {
            foreach (int id in incident.MemberList)
            {
                c.Floor.NewNpcs.RemoveAll(npc => npc.Id == id);
            }

            incident.MemberList.Clear();
        }

        // Stellt alle oder keinen auf; die Plätze liegen im Kreis um den Ort und mit freier Linie dorthin.
        private static bool TryPlace(FloorContext c, string kind, Vec2 around, int count, List<int> members)
        {
            // So weit um den Ort stehen die Beteiligten.
            const float Ring = 60f;
            var spots = new List<Vec2>();
            for (int i = 0; i < Attempts && spots.Count < count; i++)
            {
                Vec2 spot = around + Vec2.FromAngle(MathUtil.TwoPi * i / Attempts) * Ring;
                bool isApart = spots.Count == 0 || Vec2.Distance(spots[spots.Count - 1], spot) > ActorRadiusPx * 2f;
                if (isApart && Collision.IsFree(c.Floor, spot, ActorRadiusPx) && LineOfSight.IsClear(c.Floor, around, spot))
                {
                    spots.Add(spot);
                }
            }

            if (spots.Count < count)
            {
                return false;
            }

            foreach (Vec2 spot in spots)
            {
                members.Add(Spawner.Spawn(c, kind, new NpcOrigin(spot)).Id);
            }

            return true;
        }

        internal static int CountStanding(FloorContext c, IncidentState incident)
        {
            int standing = 0;
            foreach (int id in incident.MemberList)
            {
                Npc npc = c.Floor.FindNpc(id);

                // Gerade erst aufgestellt: Bis zum Ende des Schritts stehen sie in NewNpcs.
                standing += npc == null ? CountNew(c.Floor, id) : npc.IsStanding ? 1 : 0;
            }

            return standing;
        }

        private static int CountNew(FloorState floor, int id)
        {
            foreach (Npc npc in floor.NewNpcs)
            {
                if (npc.Id == id)
                {
                    return 1;
                }
            }

            return 0;
        }

        internal static Vec2 RandomOffset(FloorContext c, float min, float max)
        {
            return Vec2.FromAngle(c.World.Range(0f, MathUtil.TwoPi)) * c.World.Range(min, max);
        }

        internal static float DistanceToBrothers(FloorContext c, Vec2 pos)
        {
            float nearest = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                nearest = System.MathF.Min(nearest, Vec2.Distance(player.Pos, pos));
            }

            return nearest;
        }
    }
}
