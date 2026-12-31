using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt, was die Polizei über die Brüder weiß: nur was ein Polizist sieht oder ein Zeuge meldet. Verstecken lohnt sich
    /// darum; Streifen suchen am letzten bekannten Ort.
    /// </summary>
    internal static class PoliceKnowledge
    {
        public static void Step(FloorContext c)
        {
            WantedState wanted = c.Run.Wanted;
            WantedTuning tuning = c.Tuning.Wanted;
            PoliceState police = c.Floor.Police;
            wanted.KnownLeft = MathF.Max(0f, wanted.KnownLeft - c.Dt);
            Player seen = FindSeen(c);
            police.IsSeeingBrothers = seen != null;
            if (seen != null)
            {
                Remember(c, seen.Pos, tuning.KnownSeconds + tuning.KnownSecondsPerStar * wanted.Stars);
            }
        }

        /// <summary>Ein Ort wird bekannt; er ersetzt den alten, die Meldung bleibt mindestens so lange frisch wie bisher.</summary>
        public static void Remember(FloorContext c, Vec2 pos, float seconds)
        {
            c.Floor.Police.SearchPos = pos;
            c.Floor.Police.HasSearchPos = true;
            c.Run.Wanted.KnownLeft = MathF.Max(c.Run.Wanted.KnownLeft, seconds);
        }

        /// <summary>Falsches Signal: Die Polizei vergisst, was sie weiß, und sucht so lange an diesem Ort.</summary>
        public static void Mislead(FloorContext c, Vec2 pos, float seconds)
        {
            Forget(c);
            Remember(c, pos, seconds);
        }

        public static void Forget(FloorContext c)
        {
            c.Floor.Police.HasSearchPos = false;
            c.Floor.Police.IsSeeingBrothers = false;
            c.Run.Wanted.KnownLeft = 0f;
        }

        /// <summary>Wohin eine Streife geht. Kennt niemand einen Ort, ist es die Mitte der Karte, nie der Ort der Brüder.</summary>
        public static Vec2 SearchPos(FloorContext c)
        {
            return c.Floor.Police.HasSearchPos ? c.Floor.Police.SearchPos : c.Map.Bounds.Center;
        }

        /// <summary>Wie weit um diesen Ort gesucht wird: eng, solange jemand einen Bruder sieht, sonst breit.</summary>
        public static float SearchRadius(FloorContext c)
        {
            WantedTuning tuning = c.Tuning.Wanted;
            return c.Floor.Police.IsSeeingBrothers ? tuning.SeenScatterPx
                : c.Run.Wanted.KnownLeft > 0f ? tuning.PatrolScatterPx : tuning.SearchScatterPx;
        }

        private static Player FindSeen(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Faction != Faction.Law || !npc.IsStanding || npc.IsAlly || npc.Status.IsDisabled)
                {
                    continue;
                }

                foreach (Player player in c.Floor.PlayerList)
                {
                    if (player.IsStanding && !player.Ability.IsCloaked && !player.IsHidden
                        && Vec2.Distance(npc.Pos, player.Pos) < npc.SightPx * LampService.SightFactor(c, player)
                        && LineOfSight.IsClear(c.Floor, npc.Pos, player.Pos) && !PropCover.Hides(c, npc.Pos, player))
                    {
                        return player;
                    }
                }
            }

            return null;
        }
    }
}
