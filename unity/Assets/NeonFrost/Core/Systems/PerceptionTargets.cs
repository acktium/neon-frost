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
    /// Sucht Gegner unter Figuren: Verbündete helfen gegen Feinde, Gang streitet mit Polizei, Cyberpsychos greifen jeden an.
    /// Ein Bruder in Sicht geht immer vor.
    /// </summary>
    internal static class PerceptionTargets
    {
        // Jede Figur sieht sich nur so oft um; die Kennung verteilt sie auf verschiedene Schritte.
        private const int StepsPerLook = 15;

        public static void Look(FloorContext c, Npc npc)
        {
            NpcBrainState brain = npc.Brain;
            Actor target = brain.Mood == NpcMood.Combat ? c.Floor.FindActor(brain.TargetId) : null;
            if (target is Player)
            {
                return;
            }

            bool isTurn = (c.Floor.Tick + npc.Id) % StepsPerLook == 0;
            if (target is Npc current)
            {
                FollowTarget(c, npc, current, isTurn);
                return;
            }

            if (!isTurn || brain.Mood == NpcMood.Flee || brain.RestLeft > 0f || brain.Suspicion > 0f)
            {
                return;
            }

            Npc found = FindNearest(c, npc);
            if (found != null)
            {
                CombatMoves.EnterCombat(c, npc, found);
            }
        }

        private static void FollowTarget(FloorContext c, Npc npc, Npc current, bool isTurn)
        {
            NpcBrainState brain = npc.Brain;
            brain.SecondsSinceSeen += c.Dt;
            if (!isTurn)
            {
                return;
            }

            if (PerceptionSight.CanSee(c, npc, current))
            {
                brain.SecondsSinceSeen = 0f;
                brain.LastKnownPos = current.Pos;
            }

            Player brother = FactionRules.IsHostileToBrothers(c, npc) ? PerceptionSight.FindNearestVisible(c, npc) : null;
            if (brother != null && brain.Plan == null)
            {
                AttackDirector.CancelAll(c, npc.Id);
                CombatMoves.EnterCombat(c, npc, brother);
            }
        }

        private static Npc FindNearest(FloorContext c, Npc npc)
        {
            Npc best = null;
            BehaviorTuning behavior = c.Tuning.Behavior;
            float bestDistance = npc.Origin.Role == SpawnRole.Psycho ? behavior.PsychoFightRangePx : behavior.JoinFightRangePx;
            foreach (Npc other in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, other.Pos);
                if (distance < bestDistance && other.IsStanding && FactionRules.IsHostileTo(c, npc, other)
                    && IsWorthFighting(npc, other) && Notices(c, npc, other))
                {
                    best = other;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>Verbündete achten ringsum auf die Brüder, darum gilt für sie kein Sichtkegel.</summary>
        private static bool Notices(FloorContext c, Npc npc, Npc other)
        {
            return npc.IsAlly ? LineOfSight.IsClear(c.Floor, npc.Pos, other.Pos) : PerceptionSight.CanSee(c, npc, other);
        }

        /// <summary>Verbündete lassen Ahnungslose in Ruhe: Sie verderben den Brüdern kein Schleichen.</summary>
        private static bool IsWorthFighting(Npc npc, Npc other)
        {
            return !npc.IsAlly || other.IsBoss && other.BossFight.IsAwake || other.Brain.Mood == NpcMood.Combat;
        }
    }
}
