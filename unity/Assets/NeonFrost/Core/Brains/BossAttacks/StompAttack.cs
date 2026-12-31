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
    /// <summary>Stampfstoß: trifft jeden Bruder im angesagten Kreis; hinter einer Wand ist man sicher.</summary>
    internal sealed class StompAttack : BossAttack
    {
        private const string Sound = "boss_stomp";

        private readonly float radiusPx;
        private readonly float damage;
        private readonly float knockbackPxPerSecond;

        public StompAttack(FieldReader r) : base(r)
        {
            radiusPx = r.Float("radiusPx", 30f, 400f, "Radius");
            damage = r.Float("damage", 1f, 200f, "Schaden");
            knockbackPxPerSecond = r.Float("knockbackPxPerSecond", 0f, 2000f, "Rückstoß");
        }

        public override void Announce(FloorContext c, Npc boss, Player target)
        {
            AnnounceShape(c, boss, target, AttackShape.Circle, 0f, radiusPx);
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            AttackPlan plan = boss.Brain.Plan;
            foreach (Player player in c.Floor.PlayerList)
            {
                if (plan != null && player.IsStanding && plan.Covers(player.Pos, player.Radius)
                    && LineOfSight.IsClear(c.Floor, boss.Pos, player.Pos))
                {
                    BossHits.Strike(c, boss, player, damage, DamageType.Blunt, knockbackPxPerSecond);
                }
            }

            c.Emit(new SimEvent(SimEventKind.Sound, boss.Id, pos: boss.Pos, amount: 1f, key: Sound));
            c.Emit(new SimEvent(SimEventKind.Shake, boss.Id, pos: boss.Pos, amount: 1f));
            return true;
        }
    }
}
