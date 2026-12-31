using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Blitzschritt: sofort in Blickrichtung, durch Gegner und Kugeln hindurch. Eine Wand stoppt ihn, ein Boss wirft zurück.
    /// Wirkt immer, denn auch der Schutz allein ist eine Wirkung.
    /// </summary>
    internal sealed class Dash : Ability
    {
        // Kleiner als der halbe Körper, damit keine Ecke und kein Boss übersprungen wird.
        private const float StepPx = 5.5f;

        // Legt ein Teilschritt weniger als diesen Anteil zurück, steht etwas im Weg.
        private const float BlockedShare = 0.9f;

        private readonly float distancePx;
        private readonly float damage;
        private readonly DamageType damageType;
        private readonly float hitHalfWidthPx;
        private readonly float invulnerableSeconds;
        private readonly float bossBouncePxPerSecond;

        public Dash(FieldReader r)
        {
            distancePx = r.Float("distancePx", 50f, 500f, "Weite");
            damage = r.Float("damage", 0f, 200f, "Schaden je Gegner auf der Linie");
            damageType = r.Enum<DamageType>("damageType", "Schadensart");
            hitHalfWidthPx = r.Float("hitHalfWidthPx", 5f, 100f, "Trefferbreite nach jeder Seite der Linie");
            invulnerableSeconds = r.Float("invulnerableSeconds", 0f, 2f, "Unverwundbarkeit");
            bossBouncePxPerSecond = r.Float("bossBouncePxPerSecond", 0f, 1500f, "so stark wirft ein Boss zurück");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            Vec2 start = player.Pos;
            Vec2 direction = player.Facing;
            player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, invulnerableSeconds);
            PlayerModes.Leave(player);
            Npc boss = Travel(c, player, direction);
            HitLine(c, player, start, direction);
            if (boss != null)
            {
                player.Velocity = Vec2.Zero;
                boss.BossFight.IsAnswerDue = boss.BossFight.IsAwake;
                MotionService.Push(c, player, -direction, bossBouncePxPerSecond / c.Tuning.Combat.PlayerKnockbackFactor);
            }

            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, pos: start, dir: direction,
                amount: Vec2.Distance(start, player.Pos), key: player.Class.Id));
        }

        /// <summary>Bewegt in kleinen Teilschritten; gibt den Boss zurück, an dem es endete, sonst null.</summary>
        private Npc Travel(FloorContext c, Player player, Vec2 direction)
        {
            float left = distancePx;
            while (left > 0f)
            {
                Npc boss = FindBoss(c, player, direction);
                if (boss != null)
                {
                    return boss;
                }

                float step = MathF.Min(StepPx, left);
                Vec2 moved = MotionService.Move(c, player, direction * step);
                if (Vec2.Dot(moved, direction) < step * BlockedShare)
                {
                    return null;
                }

                left -= step;
            }

            return null;
        }

        private static Npc FindBoss(FloorContext c, Player player, Vec2 direction)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsBoss && npc.IsStanding && Geometry.CirclesOverlap(npc.Pos, npc.Radius, player.Pos, player.Radius)
                    && Vec2.Dot(npc.Pos - player.Pos, direction) > 0f)
                {
                    return npc;
                }
            }

            return null;
        }

        private void HitLine(FloorContext c, Player player, Vec2 start, Vec2 direction)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Brain.Mood == NpcMood.Flee || Geometry.DistanceToSegment(npc.Pos, start, player.Pos) > hitHalfWidthPx)
                {
                    continue;
                }

                AbilityHit.Apply(c, npc, new HitRequest
                {
                    SourceId = player.Id,
                    Side = SourceSide.Brother,
                    Damage = damage,
                    Type = damageType,
                    Pos = npc.Pos,
                    Direction = direction
                });
            }
        }
    }
}
