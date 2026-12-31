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
    /// Kette: trifft auf der angesagten Linie und zieht den Getroffenen heran; danach folgt der Stampfstoß mit
    /// eigener Ansage.
    /// </summary>
    internal sealed class ChainPullAttack : BossAttack
    {
        public const string Notice = "notices.chain_pulled";
        private const string Stomp = "stomp";

        // So viel Platz bleibt zwischen Boss und Herangezogenem.
        private const float GapPx = 26f;

        private readonly float lockSeconds;
        private readonly float lengthPx;
        private readonly float halfWidthPx;
        private readonly float damage;

        public ChainPullAttack(FieldReader r) : base(r)
        {
            lockSeconds = r.Float("lockSeconds", 0f, 5f, "Zeitpunkt in der Ansage, ab dem die Richtung feststeht");
            lengthPx = r.Float("lengthPx", 50f, 1000f, "Länge der Kette");
            halfWidthPx = r.Float("halfWidthPx", 5f, 100f, "Trefferbreite nach jeder Seite");
            damage = r.Float("damage", 1f, 200f, "Schaden");
        }

        public override void Announce(FloorContext c, Npc boss, Player target)
        {
            AnnounceShape(c, boss, target, AttackShape.Line, lockSeconds, lengthPx, halfWidthPx);
        }

        public override bool Step(FloorContext c, Npc boss)
        {
            Player caught = FindCaught(c, boss);
            if (caught == null || !BossHits.Strike(c, boss, caught, damage, DamageType.Blunt, 0f).IsApplied)
            {
                return true;
            }

            Vec2 spot = boss.Pos + boss.BossFight.AttackDirection * (boss.Radius + caught.Radius + GapPx);
            if (caught.IsStanding && Collision.IsFree(c.Floor, spot, MotionService.CollisionRadius(c.Tuning, caught)))
            {
                MotionService.Teleport(caught, spot);
                boss.BossFight.AttackCounter = 1;
                c.Notice(Notice, caught.Id);
            }

            return true;
        }

        public override string FollowUp(Npc boss)
        {
            return boss.BossFight.AttackCounter > 0 ? Stomp : "";
        }

        private static Player FindCaught(FloorContext c, Npc boss)
        {
            AttackPlan plan = boss.Brain.Plan;
            Player best = null;
            float bestDistance = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                float distance = Vec2.Distance(boss.Pos, player.Pos);
                if (plan != null && player.IsStanding && distance < bestDistance && plan.Covers(player.Pos, player.Radius)
                    && LineOfSight.IsClear(c.Floor, boss.Pos, player.Pos))
                {
                    best = player;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
