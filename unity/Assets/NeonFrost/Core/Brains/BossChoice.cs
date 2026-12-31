using System.Collections.Generic;
using NeonFrost.Core.Brains.BossAttacks;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Wählt den nächsten Angriff eines Bosses: nach Gewicht und Entfernung, nur mit MayRepeat denselben zweimal.</summary>
    internal static class BossChoice
    {
        /// <summary>Platz des gewählten Angriffs in der Phase; -1, wenn gerade keiner passt.</summary>
        public static int Pick(FloorContext c, Npc boss, Player target)
        {
            IReadOnlyList<BlockSpec> attacks = AttacksOf(boss);
            int total = 0;
            for (int i = 0; i < attacks.Count; i++)
            {
                total += WeightOf(c, boss, target, i);
            }

            if (total == 0)
            {
                return -1;
            }

            int left = c.Combat.RangeInt(0, total);
            for (int i = 0; i < attacks.Count; i++)
            {
                left -= WeightOf(c, boss, target, i);
                if (left < 0)
                {
                    return i;
                }
            }

            return -1;
        }

        public static BossAttack AttackAt(FloorContext c, Npc boss, int place)
        {
            return c.Blocks.BossAttack(SpecAt(boss, place));
        }

        /// <summary>Angriff auf diesem Platz; hinter dem letzten der Phase steht die Antwort auf eine Rolle.</summary>
        public static BlockSpec SpecAt(Npc boss, int place)
        {
            IReadOnlyList<BlockSpec> attacks = AttacksOf(boss);
            return place < attacks.Count ? attacks[place] : boss.Boss.RollAnswer[place - attacks.Count];
        }

        /// <summary>Platz der Antwort auf eine Rolle; -1, wenn der Boss keine hat.</summary>
        public static int AnswerPlace(FloorContext c, Npc boss)
        {
            int place = AttacksOf(boss).Count;
            return boss.Boss.RollAnswer.Count > 0 && AttackAt(c, boss, place) != null ? place : -1;
        }

        /// <summary>Platz des Angriffs mit diesem Typnamen in der gültigen Phase; -1, wenn sie ihn nicht kennt.</summary>
        public static int Find(FloorContext c, Npc boss, string typeName)
        {
            IReadOnlyList<BlockSpec> attacks = AttacksOf(boss);
            for (int i = 0; i < attacks.Count; i++)
            {
                if (attacks[i].TypeName == typeName && AttackAt(c, boss, i) != null)
                {
                    return i;
                }
            }

            return -1;
        }

        private static IReadOnlyList<BlockSpec> AttacksOf(Npc boss)
        {
            return boss.Boss.Phases[boss.BossFight.Phase].Attacks;
        }

        private static int WeightOf(FloorContext c, Npc boss, Player target, int place)
        {
            BossAttack attack = AttackAt(c, boss, place);
            bool isAllowed = attack != null && (attack.MayRepeat || AttacksOf(boss)[place].TypeName != boss.BossFight.LastAttack)
                && attack.CanStart(c, boss, target);
            return isAllowed ? attack.Weight : 0;
        }
    }
}
