using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt Rufe unter Kameraden: Der Ruf erreicht nahe Leute sofort, der Funkspruch alle im weiteren Umkreis erst nach
    /// einer Weile. Wer den Rufer vorher ausschaltet, verhindert ihn. Gemeldet wird der Ort beim Beginn des Rufs.
    /// </summary>
    internal static class AlarmCalls
    {
        public static void Begin(FloorContext c, Npc npc, Vec2 seenPos)
        {
            AlarmTuning tuning = c.Tuning.Alarm;
            NpcBrainState brain = npc.Brain;
            if (!CanCall(npc) || brain.CallLeft > 0f || brain.CallCooldown > 0f)
            {
                return;
            }

            bool isMachine = npc.Body == BodyKind.Robot || npc.IsFlying;
            brain.CallLeft = isMachine ? tuning.RobotCallSeconds
                : tuning.CallSeconds * (npc.Faction == Faction.Gang ? tuning.GangCallFactor : 1f);
            brain.CallPos = seenPos;
            brain.CallCooldown = tuning.CallCooldownSeconds;
            c.Emit(new SimEvent(SimEventKind.CallForHelp, npc.Id, pos: npc.Pos, amount: brain.CallLeft));
            Reach(c, npc, tuning.ShoutRadiusPx, isShout: true);
        }

        /// <summary>Zählt Rufe herunter; ein Rufer, der nicht mehr handeln kann, ruft nicht zu Ende.</summary>
        public static void Step(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                NpcBrainState brain = npc.Brain;
                brain.CallCooldown = MathF.Max(0f, brain.CallCooldown - c.Dt);
                if (brain.CallLeft <= 0f)
                {
                    continue;
                }

                if (!npc.IsStanding || npc.Status.IsDisabled || npc.IsAlly)
                {
                    brain.CallLeft = 0f;
                    continue;
                }

                brain.CallLeft -= c.Dt;
                if (brain.CallLeft <= 0f)
                {
                    brain.CallLeft = 0f;
                    c.Emit(new SimEvent(SimEventKind.CallForHelp, npc.Id, pos: npc.Pos));
                    Reach(c, npc, c.Tuning.Alarm.RadioRadiusPx, isShout: false);
                }
            }
        }

        /// <summary>Macht eine Figur wachsam und schickt sie zu einem Ort; Kämpfende und Fliehende bleiben bei ihrer Sache.</summary>
        public static void Alert(FloorContext c, Npc npc, Vec2 pos)
        {
            npc.Brain.IsAlerted = true;
            SearchMoves.Begin(c, npc, pos, c.Tuning.Stealth.NoiseSearchSeconds);
        }

        private static void Reach(FloorContext c, Npc caller, float radius, bool isShout)
        {
            foreach (Npc other in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(caller.Pos, other.Pos);
                if (other.Id == caller.Id || other.Faction != caller.Faction || distance > radius || other.Brain.IsAlerted
                    || !CanCall(other) || other.Status.IsDisabled || !GangRules.AnswersCall(caller, other))
                {
                    continue;
                }

                bool isMuffled = isShout && distance > radius * c.Tuning.Stealth.WallNoiseFactor
                    && !LineOfSight.IsClear(c.Floor, caller.Pos, other.Pos);
                if (!isMuffled && c.Blocks.Brain(other.Kind) is Brain brain && brain.IsFighter)
                {
                    // Gleiche Seite, gleicher Streit: Wer gerufen wird, weiß, dass die Brüder angefangen haben.
                    other.Brain.IsProvoked |= caller.Brain.IsProvoked;
                    Alert(c, other, caller.Brain.CallPos);
                }
            }
        }

        private static bool CanCall(Npc npc)
        {
            return npc.IsStanding && !npc.IsBoss && !npc.IsAlly && npc.Origin.Role != SpawnRole.Psycho
                && (npc.Faction == Faction.Gang || npc.Faction == Faction.Corp || npc.Faction == Faction.Law);
        }
    }
}
