using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Schickt bei Fahndung Streifen zu Fuß: angekündigt (PoliceState.IsPatrolComing, PatrolPos), von außerhalb der Sicht und
    /// nie mehr als maxActivePolice zugleich. Ist die Fahndung vorbei, gehen sie, sobald niemand hinsieht.
    /// </summary>
    internal static class AlarmPatrol
    {
        // Eine abgezogene Streife verschwindet erst weit weg oder an ihrem Ausgangspunkt, wenn niemand hinsieht.
        private const float GonePx = 780f;
        private const float GoneAtHomePx = 430f;
        private const float HomePx = 40f;

        // Suche nach einem freien Ort rings um die letzte Meldung: Versuche und nötiger Körperplatz.
        private const int GoalAttempts = 12;
        private const float GoalRoomPx = 14f;

        private const string Cop = "cop";
        private const string Swat = "swat";

        public static void Step(FloorContext c)
        {
            PoliceState police = c.Floor.Police;
            if (c.Run.Wanted.Stars == 0)
            {
                police.IsPatrolComing = false;
                police.HasRaidClock = false;
                AlarmRaid.Cancel(c);
                LeaveQuietly(c);
                return;
            }

            AlarmRaid.Step(c);
            KeepSearching(c);
            if (!WorldGate.AllowsStreetLife(c))
            {
                police.IsPatrolComing = false;
                AlarmRaid.Cancel(c);
                return;
            }

            police.PatrolLeft -= c.Dt;
            if (police.PatrolLeft > 0f)
            {
                return;
            }

            if (police.IsPatrolComing)
            {
                Arrive(c, police);
                police.IsPatrolComing = false;
                police.IsRaidComing = false;
                police.PatrolLeft = c.World.Range(c.Tuning.Wanted.PatrolGapMinSeconds, c.Tuning.Wanted.PatrolGapMaxSeconds);
            }
            else
            {
                Announce(c, police);
            }
        }

        private static void Announce(FloorContext c, PoliceState police)
        {
            WantedTuning wanted = c.Tuning.Wanted;
            if (!IsAnyoneStanding(c) || CountActive(c) >= wanted.MaxActivePolice
                || !SpawnSpots.TryFind(c, PoliceKnowledge.SearchPos(c), wanted.PatrolEntryMinPx, wanted.PatrolEntryMaxPx,
                    wanted.PatrolBrotherMinPx, out Vec2 spot, canOpenLocked: DoorRights.CanUnlock(c.Tuning.Doors, Faction.Law)))
            {
                police.PatrolLeft = c.Tuning.Wanted.PatrolRetrySeconds;
                return;
            }

            police.PatrolPos = spot;
            police.IsPatrolComing = true;
            police.PatrolLeft = c.Tuning.Wanted.PatrolWarningSeconds;
            c.Emit(new SimEvent(SimEventKind.PatrolAnnounced, pos: spot, amount: police.PatrolLeft,
                amount2: AlarmRaid.TryAnnounce(c) ? 1f : 0f));
        }

        private static void Arrive(FloorContext c, PoliceState police)
        {
            WantedTuning tuning = c.Tuning.Wanted;
            int stars = c.Run.Wanted.Stars;
            int count = System.Math.Min(stars + 1, tuning.MaxActivePolice - CountActive(c));
            bool isLate = c.Floor.Number >= tuning.SwatFromFloor;
            int swats = stars >= tuning.SwatSquadFromStars ? (isLate ? stars : stars - 1)
                : isLate && stars == tuning.SwatFromStars ? 1 : 0;
            for (int i = 0; i < count; i++)
            {
                Npc npc = Spawner.Spawn(c, i < swats ? Swat : Cop, new NpcOrigin(SpawnSpots.Beside(c, police.PatrolPos, i)));
                npc.Brain.IsAlerted = true;
                SearchMoves.Begin(c, npc, PickGoal(c), tuning.PatrolSearchSeconds);
                if (police.IsRaidComing)
                {
                    AlarmRaid.SendToHideout(c, npc, i);
                }

                Barks.TrySay(c, npc, Barks.PoliceArrives);
            }
        }

        /// <summary>Solange gefahndet wird, suchen die Streifen rings um den letzten bekannten Ort weiter.</summary>
        private static void KeepSearching(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (IsPatrol(npc) && npc.Brain.Mood == NpcMood.Calm && !npc.Status.IsDisabled)
                {
                    SearchMoves.Begin(c, npc, PickGoal(c), c.Tuning.Wanted.PatrolSearchSeconds);
                }
            }
        }

        /// <summary>Schickt alle Streifen, die niemanden vor sich haben, zum neuen Ort der Suche.</summary>
        public static void Redirect(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (IsPatrol(npc) && npc.Brain.Mood != NpcMood.Combat && !npc.Status.IsDisabled)
                {
                    SearchMoves.Begin(c, npc, PickGoal(c), c.Tuning.Wanted.PatrolSearchSeconds);
                }
            }
        }

        private static bool IsPatrol(Npc npc)
        {
            return npc.Faction == Faction.Law && npc.Origin.Key.Length == 0 && npc.IsStanding && !npc.IsAlly;
        }

        private static Vec2 PickGoal(FloorContext c)
        {
            Vec2 center = PoliceKnowledge.SearchPos(c);
            float radius = PoliceKnowledge.SearchRadius(c);
            for (int i = 0; i < GoalAttempts; i++)
            {
                Vec2 goal = center + new Vec2(c.Ai.Range(-radius, radius), c.Ai.Range(-radius, radius));
                if (c.Map.Bounds.Contains(goal) && Collision.IsFree(c.Floor, goal, GoalRoomPx))
                {
                    return goal;
                }
            }

            return center;
        }

        private static int CountActive(FloorContext c)
        {
            int count = 0;
            foreach (Npc npc in c.Floor.NpcList)
            {
                count += npc.Faction == Faction.Law && npc.IsStanding && Activity.IsNearBrothers(c, npc.Pos) ? 1 : 0;
            }

            return count;
        }

        private static void LeaveQuietly(FloorContext c)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (!IsPatrol(npc) || npc.Brain.Mood != NpcMood.Calm)
                {
                    continue;
                }

                bool isHome = Vec2.Distance(npc.Pos, npc.Origin.Home) <= HomePx;
                npc.Removed = IsUnseen(c, npc.Pos, isHome ? GoneAtHomePx : GonePx);
            }
        }

        private static bool IsUnseen(FloorContext c, Vec2 pos, float distance)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (Vec2.Distance(player.Pos, pos) < distance || LineOfSight.IsClear(c.Floor, player.Pos, pos)
                    && Activity.IsNearBrothers(c, pos))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsAnyoneStanding(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsStanding)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
