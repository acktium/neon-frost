using System;
using System.Collections.Generic;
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
    /// Lässt gefährliche Gegner auftreten: einer nach dem anderen, jeder nur einmal. Er hält kurz inne, das Spiel läuft weiter
    /// (W-40), und der erste Treffer oder eine Rolle in einen Boss beendet das Innehalten. BrainSystem fragt hier, wer stillsteht.
    /// </summary>
    internal static class EntranceSystem
    {
        internal static void Step(FloorContext c)
        {
            EntranceState entrance = c.Floor.Entrance;
            if (entrance.IsActive)
            {
                Continue(c, entrance);
                return;
            }

            entrance.PauseLeft = MathF.Max(0f, entrance.PauseLeft - c.Dt);
            if (entrance.PauseLeft > 0f)
            {
                return;
            }

            Npc next = null;
            EntranceRole role = EntranceRole.None;
            foreach (Npc npc in c.Floor.NpcList)
            {
                EntranceRole found = RoleOf(c, npc);
                if (found != EntranceRole.None && (next == null || found == EntranceRole.Boss && role != EntranceRole.Boss)
                    && !entrance.ShownList.Contains(npc.Id) && IsReady(c, npc))
                {
                    next = npc;
                    role = found;
                }
            }

            if (next != null)
            {
                Begin(c, entrance, next, role);
            }
        }

        /// <summary>Steht diese Figur gerade für ihren Auftritt still?</summary>
        internal static bool IsHolding(FloorContext c, Npc npc)
        {
            return c.Floor.Entrance.IsHolding && c.Floor.Entrance.ActorId == npc.Id;
        }

        private static void Begin(FloorContext c, EntranceState entrance, Npc npc, EntranceRole role)
        {
            EntranceTuning tuning = c.Tuning.Entrances;
            entrance.ShownList.Add(npc.Id);
            entrance.ActorId = npc.Id;
            entrance.Role = role;
            entrance.Total = role == EntranceRole.Boss ? tuning.BossSeconds
                : role == EntranceRole.Psycho ? tuning.PsychoSeconds : tuning.EliteSeconds;
            entrance.Left = entrance.Total;
            entrance.IsHolding = true;
            if (role != EntranceRole.Boss)
            {
                // Ein Boss brüllt schon beim Erwachen. Nach dem Schild braucht es die Warnmeldung nicht mehr.
                PsychoMoves.Sound(c, npc);
                c.Floor.IsPsychoAnnounced |= role == EntranceRole.Psycho;
            }
        }

        private static void Continue(FloorContext c, EntranceState entrance)
        {
            Npc npc = c.Floor.FindNpc(entrance.ActorId);
            entrance.Left -= c.Dt;
            if (npc == null || !npc.IsStanding || npc.IsAlly || entrance.Left <= 0f)
            {
                entrance.ActorId = 0;
                entrance.Role = EntranceRole.None;
                entrance.Left = 0f;
                entrance.IsHolding = false;
                entrance.PauseLeft = c.Tuning.Entrances.PauseSeconds;
                return;
            }

            float elapsed = entrance.Total - entrance.Left;
            entrance.IsHolding &= npc.SecondsSinceHurt > elapsed && npc.SecondsSinceStruck > elapsed
                && !(npc.IsBoss && npc.BossFight.IsAnswerDue);
        }

        private static EntranceRole RoleOf(FloorContext c, Npc npc)
        {
            if (npc.IsBoss)
            {
                return EntranceRole.Boss;
            }

            if (npc.Origin.Role == SpawnRole.Psycho)
            {
                return EntranceRole.Psycho;
            }

            IReadOnlyList<string> elites = c.Tuning.Entrances.EliteKinds;
            for (int i = 0; i < elites.Count && npc.AffixList.Count > 0; i++)
            {
                if (npc.Kind == elites[i])
                {
                    return EntranceRole.Elite;
                }
            }

            return EntranceRole.None;
        }

        // Mitten in einer Ansage oder einem Sprung hält niemand inne; dann tritt er danach auf.
        private static bool IsReady(FloorContext c, Npc npc)
        {
            return npc.IsStanding && !npc.IsAlly && !npc.Status.IsDisabled && npc.Brain.Plan == null && npc.Brain.SpecialLeft <= 0f
                && FactionRules.IsHostileToBrothers(c, npc)
                && (npc.IsBoss ? npc.BossFight.IsAwake : IsInView(c, npc));
        }

        // Wer hinter einer Tür in einem anderen Raum steht, soll sich nicht durch sein Schild verraten.
        private static bool IsInView(FloorContext c, Npc npc)
        {
            LevelRoom room = c.Floor.RoomAt(npc.Pos);
            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsStanding && Vec2.Distance(player.Pos, npc.Pos) <= c.Tuning.Entrances.RangePx
                    && (room == null || room == c.Floor.RoomAt(player.Pos)) && LineOfSight.IsClear(c.Floor, player.Pos, npc.Pos))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
