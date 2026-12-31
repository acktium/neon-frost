using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt den Alarm der Ebene: macht den Konzern im Umkreis wachsam, zählt herunter und gibt danach Ruhe. Rufe stehen in
    /// AlarmCalls, Verstärkung in AlarmReinforcement, Fahndung und Streifen in AlarmPolice und AlarmPatrol.
    /// </summary>
    internal static class AlarmSystem
    {
        internal static void Step(FloorContext c)
        {
            AlarmPolice.Step(c);
            AlarmPatrol.Step(c);
            AlarmCalls.Step(c);
            AlarmReinforcement.Step(c);
            StepAlarm(c);
        }

        private static void StepAlarm(FloorContext c)
        {
            AlarmState alarm = c.Floor.Alarm;
            if (!alarm.IsActive)
            {
                return;
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Faction == Faction.Corp && !npc.Brain.IsAlerted && !npc.IsAlly && !npc.IsBoss && npc.IsStanding
                    && !npc.Status.IsDisabled && Vec2.Distance(npc.Pos, alarm.Pos) <= c.Tuning.Alarm.AlarmRadiusPx
                    && c.Blocks.Brain(npc.Kind) is Brain brain && brain.IsFighter)
                {
                    AlarmCalls.Alert(c, npc, alarm.Pos);
                }
            }

            alarm.Left = MathF.Max(0f, alarm.Left - c.Dt);
            if (!alarm.IsActive)
            {
                End(c, alarm);
            }
        }

        /// <summary>Entwarnung: Wer niemanden sieht und nicht mehr sucht, ist wieder so arglos wie vorher.</summary>
        private static void End(FloorContext c, AlarmState alarm)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                npc.Brain.IsAlerted &= npc.Brain.Mood != NpcMood.Calm;
            }

            c.Emit(new SimEvent(SimEventKind.AlarmChanged, pos: alarm.Pos));
        }
    }
}
