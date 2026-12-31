using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt Vorfälle auf der Straße: höchstens einer zugleich und nur nach einer ruhigen Weile (W-10). Nie auf einer
    /// Boss-Ebene, nie drinnen, nie bei Alarm, Fahndung oder Kampf und nie, solange ein Bruder in der Bar sitzt.
    /// </summary>
    internal static class WorldEventSystem
    {
        private static readonly IReadOnlyList<IncidentKind> Kinds = new[]
        {
            IncidentKind.Shakedown, IncidentKind.Delivery, IncidentKind.Quarrel, IncidentKind.Patrol,
            IncidentKind.Santa, IncidentKind.Carol, IncidentKind.Fire, IncidentKind.Medics
        };

        internal static void Step(FloorContext c)
        {
            // Ein Ausbruch geht überall: auch drinnen und auf einer Boss-Ebene.
            WorldOutbreak.Step(c);
            if (!WorldGate.AllowsStreetLife(c))
            {
                return;
            }

            IncidentTuning tuning = c.Tuning.Economy.Incidents;
            IncidentState incident = c.Floor.Stations.Incident;
            WorldIncidents.LetLeave(c, incident);
            Traffic.Step(c);
            GangCorners.Step(c);
            incident.CalmSeconds = IsCalm(c) ? incident.CalmSeconds + c.Dt : 0f;
            if (incident.Kind == IncidentKind.GangWar)
            {
                GangWar.Step(c, incident);
                return;
            }

            if (StreetLife.Owns(incident.Kind))
            {
                StreetLife.Step(c, incident);
                return;
            }

            if (incident.IsRunning)
            {
                WorldIncidents.Step(c, incident);
                return;
            }

            if (incident.NextLeft < 0f)
            {
                incident.NextLeft = c.World.Range(tuning.FirstMinSeconds, tuning.FirstMaxSeconds);
            }

            incident.NextLeft = MathF.Max(0f, incident.NextLeft - c.Dt);
            if (incident.NextLeft > 0f)
            {
                return;
            }

            if (!CanStart(c, incident))
            {
                incident.NextLeft = tuning.RetrySeconds;
                return;
            }

            bool isStarted = TryStartAny(c, incident);
            incident.NextLeft = isStarted ? c.World.Range(tuning.GapMinSeconds, tuning.GapMaxSeconds) : tuning.NoPlaceSeconds;
        }

        /// <summary>Kein Alarm, keine Fahndung, niemand liegt und keine Figur kämpft gegen die Brüder.</summary>
        internal static bool IsCalm(FloorContext c)
        {
            if (c.Floor.Alarm.IsActive || c.Run.Wanted.Stars > 0)
            {
                return false;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsDowned || player.SecondsSinceHurt < 1f)
                {
                    return false;
                }
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && npc.Brain.Mood == NpcMood.Combat && c.Floor.FindActor(npc.Brain.TargetId) is Player)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Darf jetzt etwas Neues beginnen? Lange genug ruhig, nicht zu voll, kein Ausbruch, niemand in Bar oder Turm.</summary>
        internal static bool CanStart(FloorContext c, IncidentState incident)
        {
            IncidentTuning tuning = c.Tuning.Economy.Incidents;
            return incident.CalmSeconds >= tuning.CalmSeconds && !c.Floor.Outbreak.IsActive && !IsAnyoneInBar(c)
                && !WeatherSystem.IsEveryoneRoofed(c.Floor) && c.Floor.Traffic.VehicleList.Count == 0
                && CountActive(c) <= tuning.MaxActiveNpcs;
        }

        // Ist um die Brüder schon viel los, muss es erst wieder leerer werden.
        private static int CountActive(FloorContext c)
        {
            int count = 0;
            foreach (Npc npc in c.Floor.NpcList)
            {
                count += npc.IsStanding && Activity.IsNearBrothers(c, npc.Pos) ? 1 : 0;
            }

            return count;
        }

        private static bool TryStartAny(FloorContext c, IncidentState incident)
        {
            // Einen bestellten Krieg verdrängt nichts anderes: Klappt es jetzt nicht, dann beim nächsten Versuch.
            if (GangWar.IsDue(c) && (GangWar.TryStart(c, incident) || c.Floor.Gangs.War.EmployerNumber > 0))
            {
                return incident.IsRunning;
            }

            var choice = new List<IncidentKind>();
            for (int i = 0; i < Kinds.Count; i++)
            {
                if (!incident.RecentList.Contains(Kinds[i]))
                {
                    choice.Add(Kinds[i]);
                }
            }

            c.World.Shuffle(choice);
            for (int i = 0; i < choice.Count; i++)
            {
                if (choice[i] == IncidentKind.Patrol ? Traffic.TryStartPatrol(c, incident)
                    : StreetLife.Owns(choice[i]) ? StreetLife.TryStart(c, incident, choice[i])
                    : WorldIncidents.TryStart(c, incident, choice[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAnyoneInBar(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                LevelRoom room = c.Floor.RoomAt(player.Pos);
                if (room != null && room.Kind == RoomKind.Bar)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
