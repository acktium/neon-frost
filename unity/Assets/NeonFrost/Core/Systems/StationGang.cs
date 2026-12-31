using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Gespräch mit einer Gang: Reden hält jede Warnung an. Ihr Boss bietet dazu Arbeit im Bandenkrieg oder, wenn es keine
    /// gibt, freies Geleit gegen Wegezoll.
    /// </summary>
    internal sealed class StationGang : StationService
    {
        private const string TalkSound = "speech_blip";

        // Faktor auf die Lautstärke der Stimme im Gespräch.
        private const float TalkLevel = 1.2f;

        public override bool TryOffer(FloorContext c, Player player, Npc npc, Station station, out ServiceOffer offer)
        {
            GangCorner corner = GangRules.CornerOf(c, npc);
            if (corner == null || npc.IsAlly || !GangCorners.IsMember(corner, npc) || npc.Brain.Mood == NpcMood.Combat
                || GangRules.IsHostileToBrothers(c, npc))
            {
                return Reject(out offer);
            }

            if (npc.Origin.Role != SpawnRole.GangLeader || corner.Mood == GangMood.Friendly)
            {
                offer = new ServiceOffer("stations.talk");
            }
            else if (IsWarPossible(c))
            {
                offer = new ServiceOffer("stations.gang_job", -Reward(c));
            }
            else
            {
                GangTuning tuning = c.Tuning.Gangs;
                offer = new ServiceOffer("stations.gang_toll", Prices.OfService(c, tuning.TollCredits, tuning.TollCreditsPerFloor));
            }

            return true;
        }

        public override void Perform(FloorContext c, Player player, Npc npc, Station station)
        {
            GangCorner corner = GangRules.CornerOf(c, npc);
            bool isLeader = npc.Origin.Role == SpawnRole.GangLeader;
            bool isFriend = corner.Mood == GangMood.Friendly;
            GangCorners.Listen(c, corner);
            Brains.CombatMoves.Face(npc, player.Pos);
            c.Emit(new SimEvent(SimEventKind.Sound, player.Id, pos: npc.Pos, amount: TalkLevel, key: TalkSound));
            if (isFriend || !isLeader)
            {
                Say(c, npc, isFriend ? "barks.gang_friend" : "barks.gang_idle");
                return;
            }

            corner.Mood = GangMood.Friendly;
            if (IsWarPossible(c))
            {
                c.Floor.Gangs.War.EmployerNumber = corner.Number;
                IncidentState incident = c.Floor.Stations.Incident;
                float soon = c.Tuning.Gangs.OrderedWarSeconds;
                incident.NextLeft = incident.NextLeft < 0f ? soon : MathF.Min(incident.NextLeft, soon);
                Say(c, npc, "barks.gang_job");
                GangCorners.Notice(c, "run.gang_job", corner, Reward(c));
            }
            else
            {
                Say(c, npc, "barks.gang_toll");
                GangCorners.Notice(c, "run.gang_toll", corner);
            }
        }

        /// <summary>Lohn, wenn die eigene Seite gewinnt.</summary>
        public static int Reward(FloorContext c)
        {
            return c.Tuning.Gangs.WarRewardCredits + c.Tuning.Gangs.WarRewardCreditsPerFloor * c.Floor.Number;
        }

        private static bool IsWarPossible(FloorContext c)
        {
            GangWarState war = c.Floor.Gangs.War;
            return war.Phase == GangWarPhase.None && war.EmployerNumber == 0 && WorldGate.AllowsStreetLife(c);
        }
    }
}
