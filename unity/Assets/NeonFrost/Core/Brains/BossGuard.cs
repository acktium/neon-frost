using System;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Beantwortet Fragen rund um Bosse und ihre Helfer: Greift er gerade an, wie viele leben, wer schützt ihn?</summary>
    internal static class BossGuard
    {
        /// <summary>Sagt gerade ein anderer als diese Figur als Boss an, führt aus oder liegen Marken? Dann hat sie zu warten.</summary>
        public static bool IsAttacking(FloorState floor, int askingId)
        {
            foreach (Npc npc in floor.NpcList)
            {
                if (npc.IsBoss && npc.Id != askingId && npc.IsStanding
                    && (npc.BossFight.Step == BossStep.Announce || npc.BossFight.Step == BossStep.Execute
                        || HasMarks(floor, npc.Id)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Liegen noch scharfe Marken dieses Bosses?</summary>
        public static bool HasMarks(FloorState floor, int bossId)
        {
            foreach (Zone zone in floor.ZoneList)
            {
                if (zone.Effect == ZoneEffect.Blast && zone.State.SourceId == bossId && !zone.Removed)
                {
                    return true;
                }
            }

            return false;
        }

        public static int CountHelpers(FloorState floor, int bossId)
        {
            int count = 0;
            foreach (Npc npc in floor.NpcList)
            {
                count += npc.Brain.BossId == bossId && npc.IsStanding ? 1 : 0;
            }

            return count;
        }

        /// <summary>Anteil des Schadens, den ein Boss nimmt, solange Helfer ihn schützen.</summary>
        public static float DamageTakenFactor(FloorContext c, Npc npc)
        {
            float factor = 1f;
            foreach (Npc helper in c.Floor.NpcList)
            {
                if (npc.IsBoss && helper.Brain.BossId == npc.Id && helper.IsStanding)
                {
                    factor = MathF.Min(factor, helper.Brain.BossGuardFactor);
                }
            }

            return factor;
        }
    }
}
