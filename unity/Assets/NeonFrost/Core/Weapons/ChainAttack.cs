using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Weapons
{
    /// <summary>
    /// Schlägt als Blitz in den nächsten Gegner im Zielkegel ein und springt von dort weiter, je Sprung schwächer. Ohne Gegner
    /// trifft er das nächste Prop, sonst verpufft er sichtbar.
    /// </summary>
    internal sealed class ChainAttack : Attack
    {
        // So weit reicht der sichtbare Blitz, wenn er nichts trifft.
        private const float MissLengthFactor = 0.7f;

        private readonly float rangePx;
        private readonly float jumpRangePx;
        private readonly int maxTargets;
        private readonly float damageFactorPerJump;
        private readonly float aimHalfAngle;

        public ChainAttack(FieldReader r)
        {
            rangePx = r.Float("rangePx", 50f, 1000f, "Reichweite bis zum ersten Ziel");
            jumpRangePx = r.Float("jumpRangePx", 20f, 600f, "Sprungweite zum nächsten Ziel");
            maxTargets = r.Int("maxTargets", 1, 10, "höchstens getroffene Ziele");
            damageFactorPerJump = r.Float("damageFactorPerJump", 0.1f, 1f, "Schadensfaktor je Sprung");
            aimHalfAngle = r.Float("aimHalfAngleDegrees", 1f, 90f, "Zielkegel nach jeder Seite für das erste Ziel")
                * MathUtil.DegreesToRadians;
        }

        public override float RangePx => rangePx;

        public override AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds, float lockSeconds)
        {
            return new AttackPlan(sourceId, targetId, AttackRightKind.Ranged, AttackShape.Sector, windupSeconds, lockSeconds)
            {
                LengthPx = rangePx,
                HalfAngle = aimHalfAngle
            };
        }

        public override void Execute(FloorContext c, in AttackUse use)
        {
            Vec2 origin = use.Plan == null ? use.Origin : use.Plan.Origin;
            Vec2 direction = use.Plan == null ? use.Direction : use.Plan.Direction;
            Launcher.ReportShot(c, use, origin, direction);
            var hitIds = new int[maxTargets];
            float factor = 1f;
            Vec2 from = origin;
            for (int i = 0; i < maxTargets; i++)
            {
                Actor target = FindNext(c, use, from, direction, i == 0, hitIds);
                if (target == null)
                {
                    break;
                }

                hitIds[i] = target.Id;
                Vec2 path = target.Pos - from;
                ReportBeam(c, use, from, path, target.Id);
                AttackHits.Strike(c, use, target, path.LengthSquared > 0f ? path.Normalized : direction, factor);
                factor *= damageFactorPerJump;
                from = target.Pos;
            }

            if (hitIds[0] == 0)
            {
                StrikePropOrAir(c, use, origin, direction);
            }
        }

        private Actor FindNext(FloorContext c, in AttackUse use, Vec2 from, Vec2 direction, bool isFirst, int[] hitIds)
        {
            Actor best = null;
            float bestDistance = isFirst ? rangePx : jumpRangePx;
            foreach (Player player in c.Floor.PlayerList)
            {
                best = Nearer(c, use, player, from, direction, isFirst, hitIds, best, ref bestDistance);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                best = Nearer(c, use, npc, from, direction, isFirst, hitIds, best, ref bestDistance);
            }

            return best;
        }

        private Actor Nearer(FloorContext c, in AttackUse use, Actor actor, Vec2 from, Vec2 direction, bool isFirst, int[] hitIds,
            Actor best, ref float bestDistance)
        {
            float distance = MathF.Max(0f, Vec2.Distance(from, actor.Pos) - actor.Radius);
            if (distance >= bestDistance || Array.IndexOf(hitIds, actor.Id) >= 0 || AttackHits.IsSpared(c, use, actor)
                || use.Plan != null && !use.Plan.Covers(actor.Pos, actor.Radius)
                || isFirst && !Geometry.CircleOverlapsSector(actor.Pos, actor.Radius, from, direction, aimHalfAngle, rangePx)
                || !LineOfSight.IsClear(c.Floor, from, actor.Pos))
            {
                return best;
            }

            bestDistance = distance;
            return actor;
        }

        private void StrikePropOrAir(FloorContext c, in AttackUse use, Vec2 origin, Vec2 direction)
        {
            Prop prop = use.Side == SourceSide.Brother
                ? PropSearch.Nearest(c, origin, direction, aimHalfAngle, rangePx, needsBulletBody: true)
                : null;
            if (prop != null)
            {
                ReportBeam(c, use, origin, prop.Body.ClosestPoint(origin) - origin, prop.Id);
                PropDamageService.Damage(c, prop, use.Damage * use.BonusFactor, use.SourceId, use.Side);
                return;
            }

            Vec2 end = origin + direction * (rangePx * MissLengthFactor);
            end = Collision.FindBulletHit(c.Floor, origin, end, out WorldHit wall) ? wall.Pos : end;
            ReportBeam(c, use, origin, end - origin, 0);
        }

        private static void ReportBeam(FloorContext c, in AttackUse use, Vec2 from, Vec2 path, int targetId)
        {
            c.Emit(new SimEvent(SimEventKind.Beam, use.SourceId, targetId, from, path, key: use.Weapon.Id, flags: use.Flags));
        }
    }
}
