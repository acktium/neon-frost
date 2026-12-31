using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt die Uhr der Fahndung: Wer sich lange genug nicht blicken lässt, verliert Stern um Stern. Mit jeder Ebene beginnt
    /// sie bei null (W-36).
    /// </summary>
    internal static class AlarmPolice
    {
        // So knapp unter der Schwelle bleibt die Hitze, wenn ein Stern erlischt: Die nächste Tat bringt ihn zurück.
        private const float BelowThreshold = 0.01f;

        public static void Step(FloorContext c)
        {
            WantedState wanted = c.Run.Wanted;
            if (c.Floor.Tick <= 1)
            {
                Forget(wanted);
            }

            WantedTuning tuning = c.Tuning.Wanted;
            PoliceState police = c.Floor.Police;
            police.SecondsSinceCrime += c.Dt;
            PoliceKnowledge.Step(c);
            if (wanted.Stars == 0)
            {
                bool isCooling = police.SecondsSinceCrime > tuning.HeatDecayDelaySeconds;
                wanted.Heat = MathF.Max(0f, wanted.Heat - (isCooling ? tuning.HeatDecayPerSecond * c.Dt : 0f));
                return;
            }

            wanted.ChaseLeft -= c.Dt;
            if (police.IsSeeingBrothers)
            {
                wanted.ChaseLeft = MathF.Max(wanted.ChaseLeft, tuning.ContactSeconds + tuning.ContactSecondsPerStar * wanted.Stars);
            }

            if (wanted.ChaseLeft <= 0f)
            {
                LoseStar(c);
            }
        }

        private static void Forget(WantedState wanted)
        {
            wanted.Heat = 0f;
            wanted.Stars = 0;
            wanted.ChaseLeft = 0f;
            wanted.KnownLeft = 0f;
        }

        /// <summary>Nimmt genau einen Stern, ob die Uhr abläuft oder ein Terminal die Akte löscht; ohne Sterne geschieht nichts.</summary>
        public static void LoseStar(FloorContext c)
        {
            WantedState wanted = c.Run.Wanted;
            WantedTuning tuning = c.Tuning.Wanted;
            if (wanted.Stars == 0)
            {
                return;
            }

            if (wanted.Stars == 1)
            {
                EndHunt(c);
                return;
            }

            int before = wanted.Stars;
            wanted.Stars--;
            wanted.Heat = MathF.Min(wanted.Heat, tuning.StarHeat[wanted.Stars] - BelowThreshold);
            wanted.ChaseLeft = tuning.NextStarSeconds + tuning.NextStarSecondsPerStar * wanted.Stars;
            c.Emit(new SimEvent(SimEventKind.WantedChanged, amount: wanted.Stars, amount2: before));
        }

        /// <summary>
        /// Beendet die Fahndung ganz, ob die Uhr abläuft oder jemand sie bezahlt: keine Sterne, kein Wissen, keine Streife, und
        /// wer noch kämpft, hört auf.
        /// </summary>
        public static void EndHunt(FloorContext c, int payerId = 0, int policeId = 0)
        {
            int before = c.Run.Wanted.Stars;
            Forget(c.Run.Wanted);
            PoliceKnowledge.Forget(c);
            c.Floor.Police.IsPatrolComing = false;
            c.Emit(new SimEvent(SimEventKind.WantedChanged, payerId, policeId, amount2: before));
            StandDown(c);
        }

        /// <summary>Fahndung vorbei: Die Polizei bricht den Kampf ab und trägt nichts nach.</summary>
        private static void StandDown(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Faction != Faction.Law || !npc.IsStanding || npc.IsAlly)
                {
                    continue;
                }

                npc.Brain.IsProvoked = false;
                npc.Brain.IsAlerted = false;
                if (npc.Brain.Mood != NpcMood.Calm)
                {
                    CombatMoves.LeaveCombat(c, npc);
                    npc.Brain.Mood = NpcMood.Calm;
                    Barks.TrySay(c, npc, Barks.PoliceLeaves);
                }
            }
        }
    }
}
