using System;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Führt die Spur einer frisch gelöschten Lampe: Sieht ein Gegner die dunkle Stelle lange genug, geht genau einer nachsehen
    /// und schaltet sie wieder ein. Eine zerbrochene bleibt dunkel.
    /// </summary>
    internal static class LampTraces
    {
        public static void Begin(FloorContext c, Prop lamp, bool isDark)
        {
            lamp.State.TraceLeft = isDark ? c.Tuning.Lamps.TraceSeconds : 0f;
            lamp.State.TraceSeen = 0f;
            lamp.State.TraceFinderId = 0;
        }

        public static void Step(FloorContext c)
        {
            foreach (Prop lamp in c.Floor.PropList)
            {
                PropState state = lamp.State;
                if (state.TraceLeft <= 0f)
                {
                    continue;
                }

                state.TraceLeft = MathF.Max(0f, state.TraceLeft - c.Dt);
                if (state.TraceFinderId != 0)
                {
                    Visit(c, lamp);
                }
                else
                {
                    LookFor(c, lamp);
                }
            }
        }

        private static void LookFor(FloorContext c, Prop lamp)
        {
            LampTuning tuning = c.Tuning.Lamps;
            Npc finder = null;
            float nearest = tuning.TraceSightPx;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, lamp.Pos);
                if (distance < nearest && MayNotice(c, npc) && PerceptionSight.IsFacing(c, npc, lamp.Pos)
                    && LineOfSight.IsClear(c.Floor, npc.Pos, lamp.Pos))
                {
                    finder = npc;
                    nearest = distance;
                }
            }

            if (finder == null)
            {
                lamp.State.TraceSeen = MathF.Max(0f, lamp.State.TraceSeen - c.Dt / tuning.TraceDecaySeconds);
                return;
            }

            lamp.State.TraceSeen += c.Dt / tuning.TraceDetectSeconds;
            if (lamp.State.TraceSeen >= 1f)
            {
                lamp.State.TraceFinderId = finder.Id;
                SearchMoves.Begin(c, finder, HideoutService.AccessTo(c, lamp, finder.Pos), tuning.TraceSearchSeconds);
            }
        }

        private static void Visit(FloorContext c, Prop lamp)
        {
            Npc finder = c.Floor.FindNpc(lamp.State.TraceFinderId);
            if (finder == null || !finder.IsStanding || finder.Status.IsDisabled || finder.Brain.Mood != NpcMood.Search)
            {
                lamp.State.TraceLeft = 0f;
                return;
            }

            if (Vec2.Distance(lamp.Body.ClosestPoint(finder.Pos), finder.Pos) > c.Tuning.Lamps.RelightRangePx)
            {
                return;
            }

            lamp.State.TraceLeft = 0f;
            if (!lamp.IsDestroyed)
            {
                lamp.State.IsLit = true;
                LampService.Click(c, lamp, finder.Id);
            }
        }

        // Cyberpsychos und Bosse kümmert keine Lampe.
        private static bool MayNotice(FloorContext c, Npc npc)
        {
            return npc.IsStanding && !npc.IsBoss && !npc.IsAlly && !npc.Status.IsDisabled && npc.Faction != Faction.Psycho
                && (npc.Brain.Mood == NpcMood.Calm || npc.Brain.Mood == NpcMood.Search) && Activity.IsNearBrothers(c, npc.Pos)
                && c.Blocks.Brain(npc.Kind) is Brain brain && brain.IsFighter && FactionRules.IsHostileToBrothers(c, npc);
        }
    }
}
