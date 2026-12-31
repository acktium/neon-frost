using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Führt Figuren auf der Seite der Brüder: mitlaufen, nicht zu weit weg kämpfen, Zeit als Verbündeter zählen.</summary>
    internal static class AllyMoves
    {
        // Gehackte Gegner haben keine eigene Leine in ihrer Datei; für sie gilt diese.
        private const float LeashPx = 340f;

        /// <summary>Durchgebrannt: hinterlässt nichts, zählt nicht als Kill und alarmiert keine Kameraden.</summary>
        public static bool IsBurntOut(Npc npc)
        {
            return npc.Brain.BurnsOut && npc.AllyLeft <= 0f;
        }

        /// <summary>
        /// Zählt die Zeit als Verbündeter herunter. Danach brennt ein gehackter Roboter durch; jede andere Figur ist wieder fremd
        /// und hat alles vergessen.
        /// </summary>
        public static void StepTime(FloorContext c, Npc npc)
        {
            if (npc.AllyLeft <= 0f || float.IsInfinity(npc.AllyLeft))
            {
                return;
            }

            npc.AllyLeft = MathF.Max(0f, npc.AllyLeft - c.Dt);
            if (npc.AllyLeft <= 0f)
            {
                CombatMoves.LeaveCombat(c, npc);
                c.Emit(new SimEvent(SimEventKind.AllyChanged, c.Floor.PlayerOf(npc.AllyOf)?.Id ?? 0, npc.Id, npc.Pos));
                if (npc.Brain.BurnsOut)
                {
                    BurnOut(c, npc);
                }
            }
        }

        /// <summary>Folgt dem Bruder, zu dem sie gehört; liegt er, dem anderen.</summary>
        public static void Follow(FloorContext c, Npc npc)
        {
            Player brother = FindBrother(c, npc);
            float distance = brother == null ? 0f : Vec2.Distance(npc.Pos, brother.Pos);
            if (distance > c.Tuning.Behavior.AllyFollowFromPx)
            {
                bool isFar = distance > c.Tuning.Behavior.AllyHurryFromPx;
                CombatMoves.WalkTo(c, npc, brother.Pos, isFar ? c.Tuning.Enemies.AllyHurryFactor : 1f);
                CombatMoves.FaceWalk(npc);
            }
        }

        /// <summary>Bricht einen Kampf ab, der sie zu weit von den Brüdern wegführt.</summary>
        public static void KeepLeash(FloorContext c, Npc npc, float leashPx = LeashPx)
        {
            Player brother = npc.IsAlly && npc.Brain.Mood == NpcMood.Combat ? FindBrother(c, npc) : null;
            if (brother != null && npc.Brain.Plan == null && Vec2.Distance(npc.Pos, brother.Pos) > leashPx)
            {
                CombatMoves.LeaveCombat(c, npc);
            }
        }

        private static void BurnOut(FloorContext c, Npc npc)
        {
            // Die Schutzzeit eines Ausweichsprints darf ihn nicht als Feind zurücklassen.
            npc.InvulnerableLeft = 0f;
            DamageService.Apply(c, npc, new HitRequest
            {
                Damage = HitRequest.Overkill,
                Side = SourceSide.World,
                Type = Defs.DamageType.Energy,
                Flags = HitFlags.OverTime,
                Pos = npc.Pos
            });
            c.Notice("notices.robot_burnt_out", c.Floor.PlayerOf(npc.AllyOf)?.Id ?? 0);
        }

        private static Player FindBrother(FloorContext c, Npc npc)
        {
            Player own = c.Floor.PlayerOf(npc.AllyOf);
            if (own != null && own.IsStanding)
            {
                return own;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.IsStanding)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
