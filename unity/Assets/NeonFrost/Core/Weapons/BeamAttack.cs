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
    /// Lädt auf und trifft dann sofort alles auf einer Linie, auch hinter Wänden: die nächsten Figuren der Reihe nach, jede
    /// weitere schwächer.
    /// </summary>
    internal sealed class BeamAttack : Attack
    {
        private readonly float chargeSeconds;
        private readonly float chargeSpeedFactor;
        private readonly float rangePx;
        private readonly float halfWidthPx;
        private readonly int maxTargets;
        private readonly float damageFactorPerTarget;
        private readonly float damageFactorBehindWall;

        public BeamAttack(FieldReader r)
        {
            chargeSeconds = r.Float("chargeSeconds", 0f, 2f, "Aufladen vor dem Schuss");
            chargeSpeedFactor = r.Float("chargeSpeedFactor", 0.1f, 1f, "Tempofaktor des Trägers beim Aufladen");
            rangePx = r.Float("rangePx", 50f, 2000f, "Länge des Strahls");
            halfWidthPx = r.Float("halfWidthPx", 1f, 40f, "Trefferbreite nach jeder Seite");
            maxTargets = r.Int("maxTargets", 1, 20, "höchstens getroffene Gegner");
            damageFactorPerTarget = r.Float("damageFactorPerTarget", 0.1f, 1f, "Schadensfaktor für jeden weiteren Gegner");
            damageFactorBehindWall = r.Float("damageFactorBehindWall", 0f, 1f, "Schadensfaktor hinter einer Wand");
        }

        public override float ChargeSeconds => chargeSeconds;
        public override float ChargeSpeedFactor => chargeSpeedFactor;
        public override bool ChargesEveryShot => true;
        public override float RangePx => rangePx;

        public override AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds, float lockSeconds)
        {
            return new AttackPlan(sourceId, targetId, AttackRightKind.Ranged, AttackShape.Line, windupSeconds, lockSeconds)
            {
                LengthPx = rangePx,
                HalfWidthPx = halfWidthPx
            };
        }

        public override void Execute(FloorContext c, in AttackUse use)
        {
            Vec2 origin = use.Plan == null ? use.Origin : use.Plan.Origin;
            Vec2 direction = use.Plan == null ? use.Direction : use.Plan.Direction;
            Vec2 end = origin + direction * rangePx;
            Launcher.ReportShot(c, use, origin, direction);
            c.Emit(new SimEvent(SimEventKind.Beam, use.SourceId, pos: origin, dir: end - origin, key: use.Weapon.Id, flags: use.Flags));

            float factor = 1f;
            float lastDistance = -1f;
            int lastId = 0;
            for (int i = 0; i < maxTargets; i++)
            {
                Actor target = NextOnLine(c, use, origin, end, lastDistance, lastId);
                if (target == null)
                {
                    break;
                }

                lastDistance = Vec2.Distance(origin, target.Pos);
                lastId = target.Id;
                bool isBehindWall = !LineOfSight.IsClear(c.Floor, origin, target.Pos);
                AttackHits.Strike(c, use, target, direction, factor * (isBehindWall ? damageFactorBehindWall : 1f));
                factor *= damageFactorPerTarget;
            }

            if (use.Side == SourceSide.Brother)
            {
                HitProps(c, use, origin, end);
            }
        }

        /// <summary>Nächste Figur auf der Linie nach der zuletzt getroffenen; Gleichstand entscheidet die Kennung.</summary>
        private Actor NextOnLine(FloorContext c, in AttackUse use, Vec2 origin, Vec2 end, float lastDistance, int lastId)
        {
            Actor best = null;
            float bestDistance = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                best = Nearer(c, use, player, origin, end, lastDistance, lastId, best, ref bestDistance);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                best = Nearer(c, use, npc, origin, end, lastDistance, lastId, best, ref bestDistance);
            }

            return best;
        }

        private Actor Nearer(FloorContext c, in AttackUse use, Actor actor, Vec2 origin, Vec2 end, float lastDistance, int lastId,
            Actor best, ref float bestDistance)
        {
            float distance = Vec2.Distance(origin, actor.Pos);
            bool isAfterLast = distance > lastDistance || distance == lastDistance && actor.Id > lastId;
            if (!isAfterLast || distance >= bestDistance || AttackHits.IsSpared(c, use, actor)
                || Geometry.DistanceToSegment(actor.Pos, origin, end) > halfWidthPx + actor.Radius)
            {
                return best;
            }

            bestDistance = distance;
            return actor;
        }

        private static void HitProps(FloorContext c, in AttackUse use, Vec2 origin, Vec2 end)
        {
            foreach (Prop prop in c.Floor.PropList)
            {
                if (prop.HasBody && prop.Def.IsDestructible && prop.Def.BlocksBullets
                    && Geometry.SegmentHitsRect(origin, end, prop.Body, out _))
                {
                    PropDamageService.Damage(c, prop, use.Damage * use.BonusFactor, use.SourceId, use.Side);
                }
            }
        }
    }
}
