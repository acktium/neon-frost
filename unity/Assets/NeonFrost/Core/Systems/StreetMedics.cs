using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Sanitäter zu Fuß: Ist es nach einem Kampf im Freien lange genug ruhig, kommen sie zum letzten Gefallenen, versorgen
    /// Passanten und helfen einem Bruder auf, der inzwischen dort liegt.
    /// </summary>
    internal static class StreetMedics
    {
        /// <summary>Merkt sich den letzten Menschen, der im Freien fiel.</summary>
        public static void Remember(FloorContext c, Npc fallen)
        {
            if (fallen.Body == BodyKind.Robot || fallen.IsBoss || fallen.IsAlly || fallen.Kind == c.Tuning.Outbreak.Clone
                || !WeatherLightning.IsOpenSky(c.Floor, fallen.Pos))
            {
                return;
            }

            c.Floor.City.HasBody = true;
            c.Floor.City.BodyPos = fallen.Pos;
        }

        public static bool TryStart(FloorContext c, IncidentState incident)
        {
            CityMedics tuning = c.Tuning.City.Medics;
            CityState city = c.Floor.City;
            if (!city.HasBody || WorldIncidents.DistanceToBrothers(c, city.BodyPos) > tuning.DistanceMaxPx
                || !StreetCrew.TryCall(c, tuning.Medic, tuning.Crew, city.BodyPos, tuning.StandPx, 0f,
                    incident.MemberList))
            {
                return false;
            }

            city.HasBody = false;
            city.WorkSeconds = 0f;
            WorldIncidents.Begin(c, incident, IncidentKind.Medics, city.BodyPos, tuning.Seconds);
            c.Notice("run.medics");
            return true;
        }

        public static void Step(FloorContext c, IncidentState incident)
        {
            CityMedics tuning = c.Tuning.City.Medics;
            CityState city = c.Floor.City;
            incident.Left -= c.Dt;
            if (StreetCrew.HasArrived(c, incident))
            {
                city.WorkSeconds += c.Dt;
                foreach (int id in incident.MemberList)
                {
                    incident.HasSpoken = incident.HasSpoken
                        || c.Floor.FindNpc(id) is Npc medic && medic.IsStanding && Barks.TrySay(c, medic);
                }
            }

            bool isDone = city.WorkSeconds >= tuning.TreatSeconds;
            if (isDone)
            {
                Treat(c, tuning, incident.Center);
            }

            if (isDone || incident.Left <= 0f || incident.WithdrawLeft <= 0f || WorldIncidents.CountStanding(c, incident) == 0)
            {
                WorldIncidents.End(incident);
            }
        }

        private static void Treat(FloorContext c, CityMedics tuning, Vec2 pos)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsDowned && Vec2.Distance(player.Pos, pos) < tuning.ReviveRangePx)
                {
                    HealService.Revive(c, player, tuning.ReviveHealthFraction, tuning.ReviveInvulnerableSeconds, 0, "medics");
                    c.Notice("run.medics_revived", importance: 2);
                }
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Faction == Faction.Civil && npc.IsStanding && Vec2.Distance(npc.Pos, pos) < tuning.HealRangePx)
                {
                    HealService.Heal(c, npc, npc.MaxHealth);
                }
            }
        }
    }
}
