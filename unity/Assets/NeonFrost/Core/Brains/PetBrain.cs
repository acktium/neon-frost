using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Brains
{
    /// <summary>Tier: folgt den Brüdern, sobald sie es für sich gewonnen haben, kämpft eine Weile mit und ruht dann aus.</summary>
    internal sealed class PetBrain : Brain
    {
        private readonly float fightSeconds;
        private readonly float restSeconds;
        private readonly float leashPx;

        public PetBrain(FieldReader r)
        {
            fightSeconds = r.Float("fightSeconds", 1f, 120f, "Kampfzeit");
            restSeconds = r.Float("restSeconds", 1f, 120f, "Ruhezeit danach");
            leashPx = r.Float("leashPx", 50f, 1000f, "größter Abstand zu den Brüdern");
        }

        public override bool IsFighter => true;
        public override bool OnlyWhenProvoked => true;
        public override bool FightsBack => false;

        public override void Prepare(FloorContext c, Npc npc)
        {
            npc.Brain.FightLeft = fightSeconds;
        }

        public override void Think(FloorContext c, Npc npc)
        {
            NpcBrainState brain = npc.Brain;
            if (brain.RestLeft > 0f)
            {
                brain.RestLeft -= c.Dt;
                brain.FightLeft = fightSeconds;
            }

            AllyMoves.KeepLeash(c, npc, leashPx);
            if (brain.Mood == NpcMood.Combat && npc.IsAlly)
            {
                brain.FightLeft -= c.Dt;
                if (brain.FightLeft <= 0f && brain.Plan == null)
                {
                    brain.RestLeft = restSeconds;
                    CombatMoves.LeaveCombat(c, npc);
                    Barks.TrySay(c, npc);
                }
            }

            Attack attack = CombatMoves.AttackOf(c, npc);
            if (attack == null)
            {
                CalmMoves.Step(c, npc);
            }
            else if (CombatMoves.TryKeepFighting(c, npc, out Actor target))
            {
                StrikeMoves.Step(c, npc, attack, target);
            }
        }
    }
}
