using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Brains
{
    /// <summary>Söldnerin: wartet auf ein Angebot, läuft nach dem Anheuern mit und schießt auf alles, was die Brüder angreift.</summary>
    internal sealed class MercenaryBrain : Brain
    {
        private readonly float leashPx;

        public MercenaryBrain(FieldReader r)
        {
            leashPx = r.Float("leashPx", 50f, 1000f, "größter Abstand zu den Brüdern");
        }

        public override bool IsFighter => true;
        public override bool OnlyWhenProvoked => true;
        public override bool FightsBack => false;

        public override void Prepare(FloorContext c, Npc npc)
        {
            npc.Brain.Stance = CombatStance.Flanker;
        }

        public override void Think(FloorContext c, Npc npc)
        {
            AllyMoves.KeepLeash(c, npc, leashPx);
            Attack attack = CombatMoves.AttackOf(c, npc);
            if (attack != null && CombatMoves.TryKeepFighting(c, npc, out Actor target))
            {
                ShootMoves.Step(c, npc, attack, target, shots: 1, gapSeconds: 0f);
            }
        }
    }
}
