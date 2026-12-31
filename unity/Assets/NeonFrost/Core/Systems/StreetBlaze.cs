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
    /// Ein Brand auf der Straße: Er ist ein gewöhnliches Feuer und verletzt nur, wer hineinläuft. Nach einer Weile kommt die
    /// Feuerwehr zu Fuß und löscht; kommt sie nicht durch, brennt er kürzer.
    /// </summary>
    internal static class StreetBlaze
    {
        // Suche nach einer Stelle ohne brennbares Ding, und so weit bleibt der Weg zum Aufzug frei.
        private const int Attempts = 24;
        private const float BodyPx = 20f;
        private const float ElevatorGapPx = 220f;

        // Abstand des Anmarschs vom Rand des Feuers: eine Figur und etwas Luft.
        private const float PathGapPx = 26f;

        public static bool TryStart(FloorContext c, IncidentState incident)
        {
            CityFire tuning = c.Tuning.City.Fire;
            if (!TryFindPlace(c, tuning, out Vec2 pos))
            {
                return false;
            }

            CityState city = c.Floor.City;
            city.Fire = ZoneService.StartFire(c, pos, tuning.RadiusPx, tuning.Seconds, 0, SourceSide.World);
            city.AlarmLeft = tuning.AlarmSeconds;
            city.IsCrewCalled = false;
            city.WorkSeconds = 0f;
            WorldIncidents.Begin(c, incident, IncidentKind.Fire, pos, tuning.Seconds);
            c.Notice("run.fire", importance: 2);
            return true;
        }

        public static void Step(FloorContext c, IncidentState incident)
        {
            CityFire tuning = c.Tuning.City.Fire;
            CityState city = c.Floor.City;
            incident.Left -= c.Dt;
            city.AlarmLeft -= c.Dt;
            if (!city.IsCrewCalled && city.AlarmLeft <= 0f)
            {
                CallCrew(c, incident, tuning);
            }

            Spray(c, incident, tuning);
            bool isOut = city.WorkSeconds >= tuning.SpraySeconds;
            if (!isOut && incident.Left > 0f && incident.WithdrawLeft > 0f)
            {
                return;
            }

            if (isOut)
            {
                c.Notice("run.fire_out");
            }

            city.Fire.State.SecondsLeft = 0f;
            city.Fire = null;
            city.SprayerList.Clear();
            WorldIncidents.End(incident);
        }

        private static void CallCrew(FloorContext c, IncidentState incident, CityFire tuning)
        {
            CityState city = c.Floor.City;
            if (StreetCrew.TryCall(c, tuning.Fireman, tuning.Crew, incident.Center, tuning.StandPx, tuning.RadiusPx + PathGapPx,
                incident.MemberList))
            {
                city.IsCrewCalled = true;
                incident.Left = city.Fire.State.SecondsLeft;
                c.Notice("run.fire_crew");
                return;
            }

            // Vielleicht stehen die Brüder gleich anders; bis dahin gilt die kurze Frist.
            city.AlarmLeft = tuning.RetrySeconds;
            incident.Left = MathF.Min(incident.Left, tuning.LonelySeconds - tuning.AlarmSeconds);
        }

        private static void Spray(FloorContext c, IncidentState incident, CityFire tuning)
        {
            CityState city = c.Floor.City;
            city.SprayerList.Clear();
            foreach (int id in incident.MemberList)
            {
                Npc fireman = c.Floor.FindNpc(id);
                if (fireman == null || !fireman.IsStanding || fireman.Status.IsDisabled || fireman.Brain.Mood != NpcMood.Calm
                    || Vec2.Distance(fireman.Pos, incident.Center) > tuning.SprayRangePx
                    || !LineOfSight.IsClear(c.Floor, fireman.Pos, incident.Center, ignoresProps: true))
                {
                    continue;
                }

                city.SprayerList.Add(id);
                fireman.Facing = (incident.Center - fireman.Pos).Normalized;
                incident.HasSpoken = incident.HasSpoken || Barks.TrySay(c, fireman);
            }

            city.WorkSeconds += c.Dt * city.SprayerList.Count / tuning.Crew;
            city.Fire.Radius = MathF.Max(tuning.SmallestRadiusPx, tuning.RadiusPx - city.WorkSeconds * tuning.ShrinkPxPerSecond);
        }

        // Am liebsten brennt etwas, das dort schon steht; sonst eine freie Stelle.
        private static bool TryFindPlace(FloorContext c, CityFire tuning, out Vec2 pos)
        {
            var places = new List<Vec2>();
            foreach (Prop prop in c.Floor.PropList)
            {
                if (!prop.IsDestroyed && Contains(tuning.Props, prop.Def.Id) && IsAllowed(c, tuning, prop.Pos))
                {
                    places.Add(prop.Pos);
                }
            }

            if (places.Count > 0)
            {
                pos = c.World.Pick(places);
                return true;
            }

            for (int i = 0; i < Attempts; i++)
            {
                pos = c.World.Pick(c.Floor.PlayerList).Pos + WorldIncidents.RandomOffset(c, tuning.DistanceMinPx, tuning.DistanceMaxPx);
                if (IsAllowed(c, tuning, pos) && Collision.IsFree(c.Floor, pos, BodyPx))
                {
                    return true;
                }
            }

            pos = default;
            return false;
        }

        private static bool IsAllowed(FloorContext c, CityFire tuning, Vec2 pos)
        {
            float distance = WorldIncidents.DistanceToBrothers(c, pos);
            if (distance < tuning.DistanceMinPx || distance > tuning.DistanceMaxPx || !WeatherLightning.IsOpenSky(c.Floor, pos)
                || Vec2.Distance(pos, c.Floor.Elevator.Pos) < ElevatorGapPx)
            {
                return false;
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && Vec2.Distance(npc.Pos, pos) < tuning.RadiusPx + tuning.ClearancePx)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Contains(IReadOnlyList<string> kinds, string kind)
        {
            for (int i = 0; i < kinds.Count; i++)
            {
                if (kinds[i] == kind)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
