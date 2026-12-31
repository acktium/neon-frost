using System;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Führt die Jagd auf einen Versteckten: Wer dicht davor sucht, bemerkt ihn nach einer Weile; wer davon weiß, geht hin und
    /// reißt das Versteck auf. Immer nur einer zur selben Zeit, damit es lesbar bleibt (W-10). Danach gerät es in Vergessenheit.
    /// </summary>
    internal static class HideoutHunt
    {
        public static void Step(FloorContext c, Player player, Prop prop)
        {
            HideoutState hideout = player.Hideout;
            if (hideout.KnownLeft <= 0f)
            {
                Discover(c, player, prop);
                return;
            }

            Npc opener = OpenerOf(c, player, prop);
            hideout.OpenSeconds = opener != null && IsAt(c, opener, prop) ? hideout.OpenSeconds + c.Dt : 0f;
            if (hideout.OpenSeconds >= c.Tuning.Hideout.OpenSeconds)
            {
                HideoutService.PullOut(c, player, opener);
                return;
            }

            if (hideout.OpenSeconds > 0f)
            {
                return;
            }

            if (opener != null)
            {
                Send(c, opener, hideout);
            }

            hideout.KnownLeft -= c.Dt;
            if (hideout.KnownLeft <= 0f)
            {
                Forget(hideout);
                c.Notice("notices.hideout_forgotten", player.Id);
            }
        }

        /// <summary>Reißt diese Figur gerade ein Versteck auf? Dann steht sie davor und tut sonst nichts.</summary>
        public static bool IsOpening(FloorContext c, Npc npc)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsHidden && player.Hideout.OpenerId == npc.Id && player.Hideout.OpenSeconds > 0f
                    && npc.Brain.Mood != NpcMood.Combat)
                {
                    CombatMoves.Face(npc, player.Pos);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Würde diese Figur den Bruder angreifen, wenn sie ihn sähe?</summary>
        public static bool IsEnemy(FloorContext c, Npc npc, Player player)
        {
            return npc.IsStanding && !npc.IsBoss && !npc.IsAlly && !npc.Status.IsDisabled && npc.Brain.Mood != NpcMood.Flee
                && c.Blocks.Brain(npc.Kind) is Brain brain && brain.IsFighter
                && FactionRules.IsHostileToBrothers(c, npc) && FactionRules.IsTarget(c, npc, player);
        }

        private static void Discover(FloorContext c, Player player, Prop prop)
        {
            HideoutTuning tuning = c.Tuning.Hideout;
            HideoutState hideout = player.Hideout;
            Npc finder = null;
            float best = 0f;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float speed = DiscoverSpeed(c, npc, player, prop);
                finder = speed > best ? npc : finder;
                best = MathF.Max(best, speed);
            }

            if (finder == null)
            {
                hideout.Discovery = MathF.Max(0f, hideout.Discovery - c.Dt / tuning.DiscoverDecaySeconds);
                return;
            }

            hideout.Discovery = MathF.Min(1f, hideout.Discovery + c.Dt * best / tuning.DiscoverSeconds);
            if (hideout.Discovery >= 1f)
            {
                hideout.Discovery = 0f;
                hideout.WitnessList.Add(finder.Id);
                hideout.KnownLeft = tuning.KnownSeconds;
                c.Notice("notices.hideout_found", player.Id, importance: 2);
            }
        }

        /// <summary>Wie schnell diese Figur ihn bemerkt; 0, wenn sie zu weit weg ist, wegsieht oder ihm nichts will.</summary>
        private static float DiscoverSpeed(FloorContext c, Npc npc, Player player, Prop prop)
        {
            HideoutTuning tuning = c.Tuning.Hideout;
            bool isSearching = npc.Brain.Mood == NpcMood.Search;
            float range = isSearching ? tuning.DiscoverRangePx : tuning.CalmRangePx;
            float distance = Vec2.Distance(prop.Body.ClosestPoint(npc.Pos), npc.Pos);
            if (distance > range || npc.Brain.Mood == NpcMood.Combat || !IsEnemy(c, npc, player)
                || !PerceptionSight.IsFacing(c, npc, prop.Body.Center) || !LineOfSight.IsClear(c.Floor, npc.Pos, prop.Body.Center))
            {
                return 0f;
            }

            return MathUtil.Lerp(tuning.DiscoverNearFactor, tuning.DiscoverFarFactor, distance / range)
                * (isSearching ? 1f : tuning.CalmDiscoverFactor);
        }

        /// <summary>Wer ihn holen geht: der Bisherige, solange er kann, sonst der Nächste, der davon weiß.</summary>
        private static Npc OpenerOf(FloorContext c, Player player, Prop prop)
        {
            HideoutState hideout = player.Hideout;
            Npc current = c.Floor.FindNpc(hideout.OpenerId);
            if (current != null && CanOpen(c, current, player))
            {
                return current;
            }

            Npc nearest = null;
            float best = float.MaxValue;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, prop.Pos);
                bool knows = hideout.WitnessList.Contains(npc.Id)
                    || hideout.IsReported && distance <= c.Tuning.Hideout.ReportRangePx;
                if (knows && distance < best && CanOpen(c, npc, player))
                {
                    nearest = npc;
                    best = distance;
                }
            }

            hideout.OpenerId = nearest == null ? 0 : nearest.Id;
            hideout.OpenSeconds = 0f;
            return nearest;
        }

        private static bool CanOpen(FloorContext c, Npc npc, Player player)
        {
            return npc.Brain.Mood != NpcMood.Combat && IsEnemy(c, npc, player);
        }

        private static bool IsAt(FloorContext c, Npc npc, Prop prop)
        {
            return Vec2.Distance(prop.Body.ClosestPoint(npc.Pos), npc.Pos) <= c.Tuning.Hideout.OpenReachPx
                && LineOfSight.IsClear(c.Floor, npc.Pos, prop.Body.Center);
        }

        private static void Send(FloorContext c, Npc opener, HideoutState hideout)
        {
            // Nur wenn sie nicht schon unterwegs ist, sonst suchte sie in jedem Schritt einen neuen Weg.
            if (opener.Brain.Mood != NpcMood.Search || opener.Brain.LastKnownPos != hideout.AccessPos)
            {
                SearchMoves.Begin(c, opener, hideout.AccessPos, hideout.KnownLeft);
            }
        }

        private static void Forget(HideoutState hideout)
        {
            hideout.KnownLeft = 0f;
            hideout.WitnessList.Clear();
            hideout.IsReported = false;
            hideout.OpenerId = 0;
        }
    }
}
