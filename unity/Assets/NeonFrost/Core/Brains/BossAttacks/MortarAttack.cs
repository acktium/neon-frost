using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains.BossAttacks
{
    /// <summary>Mörser: Die erste Marke liegt auf dem Bruder, weitere daneben; alle sind vom Beginn der Ansage an zu sehen.
    /// Er zerlegt auch die Deckung.</summary>
    internal sealed class MortarAttack : BossAttack
    {
        private readonly int marksPerBrother;
        private readonly float fuseSeconds;
        private readonly float fuseStepSeconds;
        private readonly float scatterMinPx;
        private readonly float scatterMaxPx;
        private readonly float radiusPx;
        private readonly float damage;

        public MortarAttack(FieldReader r) : base(r)
        {
            marksPerBrother = r.Int("marksPerBrother", 1, 5, "Marken je Bruder");
            fuseSeconds = r.Float(PlannedBossAttacks.FuseField, 0.5f, 5f, "Zünder der ersten Marke nach der Ansage");
            fuseStepSeconds = r.Float("fuseStepSeconds", 0f, 2f, "späterer Zünder jeder weiteren Marke");
            scatterMinPx = r.Float("scatterMinPx", 0f, 300f, "kleinster Abstand der weiteren Marken zum Bruder");
            scatterMaxPx = r.Float("scatterMaxPx", 0f, 300f, "größter Abstand der weiteren Marken zum Bruder");
            radiusPx = r.Float("radiusPx", 20f, 200f, "Radius jedes Einschlags");
            damage = r.Float("damage", 1f, 200f, "Schaden je Einschlag");
        }

        public override bool CanStart(FloorContext c, Npc boss, Player target)
        {
            return base.CanStart(c, boss, target) && !BossGuard.HasMarks(c.Floor, boss.Id);
        }

        public override void Announce(FloorContext c, Npc boss, Player target)
        {
            float first = AnnounceSeconds + fuseSeconds;
            AttackDirector.AnnounceMarks(c, boss.Id, target.Id, target.Pos, first);
            foreach (Player player in c.Floor.PlayerList)
            {
                for (int i = 0; i < marksPerBrother && player.IsStanding; i++)
                {
                    Vec2 beside = Vec2.FromAngle(c.Combat.Range(0f, MathUtil.TwoPi), c.Combat.Range(scatterMinPx, scatterMaxPx));
                    BossHits.Mark(c, boss, i == 0 ? player.Pos : player.Pos + beside, radiusPx, damage,
                        first + i * fuseStepSeconds, sparesWorld: false);
                }
            }
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            return true;
        }
    }
}
