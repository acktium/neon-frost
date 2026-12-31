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
    /// <summary>
    /// Geschenkteppich: Reihen markierter Bomben vom Boss weg; jede zweite Reihe liegt auf Lücke, dazwischen kann
    /// man stehen.
    /// </summary>
    internal sealed class BombCarpetAttack : BossAttack
    {
        private readonly int rows;
        private readonly int bombsPerRow;
        private readonly float firstRowPx;
        private readonly float rowGapPx;
        private readonly float bombGapPx;
        private readonly float fuseSeconds;
        private readonly float fuseStepSeconds;
        private readonly float radiusPx;
        private readonly float damage;

        public BombCarpetAttack(FieldReader r) : base(r)
        {
            rows = r.Int("rows", 1, 6, "Reihen");
            bombsPerRow = r.Int("bombsPerRow", 1, 8, "Geschenke je Reihe");
            firstRowPx = r.Float("firstRowPx", 0f, 600f, "Abstand der ersten Reihe zum Boss");
            rowGapPx = r.Float("rowGapPx", 50f, 400f, "Abstand der Reihen");
            bombGapPx = r.Float("bombGapPx", 50f, 500f, "Abstand der Geschenke in einer Reihe");
            fuseSeconds = r.Float(PlannedBossAttacks.FuseField, 0.5f, 5f, "Zünder der ersten Reihe nach der Ansage");
            fuseStepSeconds = r.Float("fuseStepSeconds", 0f, 2f, "späterer Zünder jeder weiteren Reihe");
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
            AttackDirector.AnnounceMarks(c, boss.Id, target.Id, boss.Pos, first);
            Vec2 forward = CombatMoves.Face(boss, target.Pos);
            for (int row = 0; row < rows; row++)
            {
                float shift = row % 2 == 0 ? 0f : 0.5f;
                Vec2 middle = boss.Pos + forward * (firstRowPx + row * rowGapPx);
                for (int i = 0; i < bombsPerRow; i++)
                {
                    Vec2 pos = middle + forward.Perpendicular * ((i - (bombsPerRow - 1) * 0.5f + shift) * bombGapPx);
                    if (c.Map.Contains(c.Map.ToTile(pos.X), c.Map.ToTile(pos.Y)))
                    {
                        BossHits.Mark(c, boss, pos, radiusPx, damage, first + row * fuseStepSeconds, sparesWorld: true);
                    }
                }
            }
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            return true;
        }
    }
}
