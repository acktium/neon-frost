using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Brains
{
    /// <summary>Nahkämpfer: drängt heran, sagt den Schlag an und schlägt zu. Der Ablauf steht in StrikeMoves.</summary>
    internal sealed class BrawlerBrain : Brain
    {
        private readonly CombatStance stance;
        private readonly bool onlyWhenProvoked;
        private readonly bool attacksEveryone;

        public BrawlerBrain(FieldReader r)
        {
            stance = BrainFields.Stance(r);
            onlyWhenProvoked = BrainFields.OnlyWhenProvoked(r);
            attacksEveryone = r.BoolOr("attacksEveryone", false, "greift alle Lebenden an, nicht nur die Brüder");
        }

        public override bool IsFighter => true;
        public override bool OnlyWhenProvoked => onlyWhenProvoked;
        public override bool AttacksEveryone => attacksEveryone;

        public override void Prepare(FloorContext c, Npc npc)
        {
            npc.Brain.Stance = stance;
            RoleSetup.Apply(c, npc);
        }

        public override void Think(FloorContext c, Npc npc)
        {
            AllyMoves.KeepLeash(c, npc);
            Attack attack = CombatMoves.AttackOf(c, npc);
            if (attack != null && CombatMoves.TryKeepFighting(c, npc, out Actor target) && !PsychoMoves.TryAct(c, npc, target))
            {
                StrikeMoves.Step(c, npc, attack, target);
            }
        }
    }
}
