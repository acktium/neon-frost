using System;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Lässt friedliche Leute ab und zu von selbst reden, wenn ein Bruder vorbeigeht: aus der Gruppe ihrer Rolle oder Art,
    /// über einen nahen Vorfall, und hoffnungsvoller, sobald der Strom wieder da ist.
    /// </summary>
    internal static class Chatter
    {
        private const string Idle = "barks.civil_idle";
        private const string Hope = "barks.civil_hope";
        private const string Watching = "barks.ev_watch";
        public const string Singer = "barks.singer";
        private const string Informant = "barks.informant";
        private const string Guest = "barks.guest";

        // Wer nur Schreckensrufe kennt, redet in Ruhe wie die Passanten.
        private const string Fleeing = "barks.civil_flee";

        public static void Prepare(FloorContext c, Npc npc)
        {
            npc.Brain.ChatterLeft = c.World.Range(0f, c.Tuning.Enemies.ChatterFirstMaxSeconds);
        }

        public static void Step(FloorContext c, Npc npc)
        {
            EnemyTuning tuning = c.Tuning.Enemies;
            NpcBrainState brain = npc.Brain;
            brain.ChatterLeft = MathF.Max(0f, brain.ChatterLeft - c.Dt);
            if (brain.ChatterLeft > 0f || brain.Mood != NpcMood.Calm)
            {
                return;
            }

            brain.ChatterLeft = c.World.Range(tuning.ChatterMinSeconds, tuning.ChatterMaxSeconds);
            if (IsBrotherNear(c, npc.Pos, tuning.ChatterRangePx) && c.World.Chance(tuning.ChatterChance))
            {
                Barks.TrySay(c, npc, GroupOf(c, npc));
            }
        }

        /// <summary>Worüber diese Figur gerade redet, von selbst wie auf Ansprache.</summary>
        public static string GroupOf(FloorContext c, Npc npc)
        {
            IncidentState incident = c.Floor.Stations.Incident;
            string own = npc.Enemy.Barks;
            if (npc.Origin.Role == SpawnRole.Informant)
            {
                return Informant;
            }

            if (npc.Origin.Role == SpawnRole.Singer)
            {
                return Singer;
            }

            if (own.Length > 0 && own != Idle && own != Fleeing)
            {
                return own;
            }

            if (incident.IsRunning && Vec2.Distance(incident.Center, npc.Pos) < c.Tuning.Enemies.WatchRangePx)
            {
                return Watching;
            }

            return npc.Origin.Role == SpawnRole.Guest ? Guest : c.Floor.Elevator.IsOpen ? Hope : Idle;
        }

        /// <summary>Gewöhnlicher Bewohner ohne eigene Rolle; nicht Rudi, Geiseln, Einsatzkräfte oder Sänger.</summary>
        public static bool IsResident(Npc npc)
        {
            if (npc.IsBoss)
            {
                return false;
            }

            string own = npc.Enemy.Barks;
            return npc.Faction == Faction.Civil && npc.Origin.Role != SpawnRole.Informant && npc.Origin.Role != SpawnRole.Singer
                && (own.Length == 0 || own == Idle || own == Fleeing);
        }

        private static bool IsBrotherNear(FloorContext c, Vec2 pos, float range)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (Vec2.Distance(player.Pos, pos) < range)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
