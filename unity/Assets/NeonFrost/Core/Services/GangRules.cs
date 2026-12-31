using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Beantwortet, wen eine Gang mit eigenem Revier angreift. Für sie zählen weder Ebene noch Alarm noch Fahndung, sondern nur
    /// die Laune ihrer Ecke; im Bandenkrieg zählt die Seite.
    /// </summary>
    internal static class GangRules
    {
        /// <summary>Ecke, zu der diese Figur gehört; null bei allen anderen, auch bei übergelaufenen Cyberpsychos.</summary>
        public static GangCorner CornerOf(FloorContext c, Npc npc)
        {
            return npc.Faction == Faction.Gang ? c.Floor.Gangs.CornerOf(npc.Origin.Group) : null;
        }

        /// <summary>Gelten für ihr Verhältnis zu den Brüdern diese Regeln statt der allgemeinen?</summary>
        public static bool Decides(FloorContext c, Npc npc)
        {
            return npc.Brain.IsLeavingWar || CornerOf(c, npc) != null;
        }

        /// <summary>Nur fragen, wenn Decides wahr ist.</summary>
        public static bool IsHostileToBrothers(FloorContext c, Npc npc)
        {
            return npc.Brain.IsProvoked || !npc.Brain.IsLeavingWar && CornerOf(c, npc).Mood == GangMood.Hostile;
        }

        public static bool IsWarFighter(Npc npc)
        {
            return npc.Brain.WarSide != 0;
        }

        /// <summary>Die beiden Seiten treffen nur einander, und nur, solange gekämpft wird.</summary>
        public static bool AreWarEnemies(FloorContext c, Npc a, Npc b)
        {
            return IsWarFighter(a) && IsWarFighter(b) && a.Brain.WarSide != b.Brain.WarSide
                && c.Floor.Gangs.War.Phase == GangWarPhase.Fighting;
        }

        /// <summary>Hören sie aufeinander? Eine Gang mit Revier folgt nur dem Ruf der eigenen Leute.</summary>
        public static bool AnswersCall(Npc caller, Npc other)
        {
            return string.Equals(caller.Origin.Group, other.Origin.Group, StringComparison.Ordinal);
        }
    }
}
