using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Brains
{
    /// <summary>Schütze: hält Abstand nach seiner Stellung und schießt angesagte Salven. Der Ablauf steht in ShootMoves.</summary>
    internal sealed class ShooterBrain : Brain
    {
        private readonly CombatStance stance;
        private readonly int shotsPerAttack;
        private readonly float shotGapSeconds;
        private readonly bool onlyWhenProvoked;

        public ShooterBrain(FieldReader r)
        {
            stance = BrainFields.Stance(r);
            shotsPerAttack = r.Int("shotsPerAttack", 1, 5, "Schüsse je Angriff");
            shotGapSeconds = r.FloatOr("shotGapSeconds", 0.1f, 1f, 0.22f, "Abstand der Schüsse eines Angriffs");
            onlyWhenProvoked = BrainFields.OnlyWhenProvoked(r);
        }

        public override bool IsFighter => true;
        public override bool OnlyWhenProvoked => onlyWhenProvoked;

        public override void Prepare(FloorContext c, Npc npc)
        {
            // Gemischte Trupps verteilen sich nach dem Platz, nicht nach Zufall: So bleibt die Aufstellung lesbar.
            bool isEven = (c.Map.ToTile(npc.Pos.X) + c.Map.ToTile(npc.Pos.Y)) % 2 == 0;
            npc.Brain.Stance = stance != CombatStance.Mixed ? stance : isEven ? CombatStance.Flanker : CombatStance.Anchor;
            RoleSetup.Apply(c, npc);
        }

        public override void Think(FloorContext c, Npc npc)
        {
            AllyMoves.KeepLeash(c, npc);
            Attack attack = CombatMoves.AttackOf(c, npc);
            if (attack != null && CombatMoves.TryKeepFighting(c, npc, out Actor target) && !PsychoMoves.TryAct(c, npc, target))
            {
                ShootMoves.Step(c, npc, attack, target, shotsPerAttack, shotGapSeconds);
            }
        }
    }
}
