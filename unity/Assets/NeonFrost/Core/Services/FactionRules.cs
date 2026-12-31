using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Beantwortet, wer wen angreift. Alle Regeln stehen hier; kein Baustein fragt selbst nach Seiten. Gangs und Konzern
    /// brauchen auf jeder Ebene einen Anlass; welcher es war, sagt ReasonOf.
    /// </summary>
    internal static class FactionRules
    {
        /// <summary>Greift diese Figur die Brüder an, sobald sie sie sieht?</summary>
        public static bool IsHostileToBrothers(FloorContext c, Npc npc)
        {
            if (npc.IsAlly)
            {
                return false;
            }

            if (GangRules.Decides(c, npc))
            {
                return GangRules.IsHostileToBrothers(c, npc);
            }

            if (npc.IsBoss || npc.Brain.IsProvoked || npc.Faction == Faction.Psycho)
            {
                return true;
            }

            Brain brain = c.Blocks.Brain(npc.Kind);
            if (brain == null || !brain.IsFighter)
            {
                return false;
            }

            if (npc.Faction == Faction.Law)
            {
                return c.Run.Wanted.Stars > 0;
            }

            if (brain.OnlyWhenProvoked)
            {
                return false;
            }

            switch (npc.Faction)
            {
                case Faction.Gang:
                    // Eine Gang mit eigenem Viertel bleibt friedlich, bis man einen von ihnen reizt (BrainReactions).
                    return npc.Origin.Group.Length == 0 && (npc.Brain.IsAlerted || c.Floor.Alarm.IsActive || c.Run.Wanted.Stars > 0);
                case Faction.Corp:
                    // Wer sich hat bestechen lassen, sieht weg, solange ihm niemand etwas tut.
                    return !npc.Brain.IsServed && (IsCorpOnWatch(c, npc) || IsAnyoneTrespassing(c));
                default:
                    return false;
            }
        }

        /// <summary>
        /// Warum greift sie die Brüder an? Leer, wenn es nichts zu erklären gibt: Bosse, Cyberpsychos, Polizei (die Sterne sagen
        /// es) und Gangs mit Revier (ihre Warnung sagt es). Setzt voraus, dass sie den Brüdern feindlich ist.
        /// </summary>
        public static string ReasonOf(FloorContext c, Npc npc)
        {
            bool isExplained = npc.IsBoss || npc.Origin.Role == SpawnRole.Psycho || GangRules.Decides(c, npc)
                || npc.Faction != Faction.Gang && npc.Faction != Faction.Corp;
            return isExplained ? AttackReasons.None
                : npc.Brain.IsProvoked ? AttackReasons.Provoked
                : c.Floor.Alarm.IsActive ? AttackReasons.Alarm
                : npc.Faction == Faction.Gang && c.Run.Wanted.Stars > 0 ? AttackReasons.Wanted
                : npc.Brain.IsAlerted ? AttackReasons.Called : AttackReasons.Trespassing;
        }

        /// <summary>
        /// Darf sie diesen Bruder angreifen? Eine arglose Konzernwache kümmert sich nur um den, der im Sperrbereich steht.
        /// Setzt voraus, dass sie den Brüdern feindlich ist.
        /// </summary>
        public static bool IsTarget(FloorContext c, Npc npc, Player player)
        {
            return npc.IsBoss || npc.Faction != Faction.Corp || IsCorpOnWatch(c, npc) || DeviceSight.IsTrespassing(c.Floor, player);
        }

        /// <summary>Greift a die Figur b an?</summary>
        public static bool IsHostileTo(FloorContext c, Npc a, Npc b)
        {
            if (a.Id == b.Id)
            {
                return false;
            }

            if (a.IsAlly || b.IsAlly)
            {
                return a.IsAlly != b.IsAlly && IsHostileToBrothers(c, a.IsAlly ? b : a);
            }

            if (a.Faction == Faction.Psycho || b.Faction == Faction.Psycho)
            {
                return a.Faction != b.Faction && c.Blocks.Brain(a.Kind) is Brain brain && brain.IsFighter;
            }

            if (GangRules.IsWarFighter(a) || GangRules.IsWarFighter(b))
            {
                return GangRules.AreWarEnemies(c, a, b);
            }

            return IsGangAgainstOrder(a, b) || IsGangAgainstOrder(b, a);
        }

        /// <summary>
        /// Ihm etwas anzutun ist ein Verbrechen: Passanten immer, Polizisten, solange nicht nach den Brüdern gefahndet wird.
        /// Dass er sich gegen einen Angriff wehrt, macht ihn nicht schuldig.
        /// </summary>
        public static bool IsInnocent(FloorContext c, Npc npc)
        {
            return !npc.IsAlly && (npc.Faction == Faction.Civil || npc.Faction == Faction.Law && c.Run.Wanted.Stars == 0);
        }

        /// <summary>Streunende Gangs liegen mit Polizei und Konzern im Streit; eine Gang mit eigenem Viertel bleibt unter sich.</summary>
        private static bool IsGangAgainstOrder(Npc gang, Npc order)
        {
            return gang.Faction == Faction.Gang && gang.Origin.Group.Length == 0
                && (order.Faction == Faction.Law || order.Faction == Faction.Corp);
        }

        /// <summary>Darf ein Schaden von source an target ankommen? Freunde treffen einander nie; source null heißt: schon tot.</summary>
        public static bool MayHurt(FloorContext c, Npc source, Npc target)
        {
            return source == null ? target.IsAlly : IsHostileTo(c, source, target);
        }

        /// <summary>Greift jeden Bruder an, wo auch immer er steht.</summary>
        private static bool IsCorpOnWatch(FloorContext c, Npc npc)
        {
            return npc.Brain.IsAlerted || npc.Brain.IsProvoked || c.Floor.Alarm.IsActive;
        }

        private static bool IsAnyoneTrespassing(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (DeviceSight.IsTrespassing(c.Floor, player))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
