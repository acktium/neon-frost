using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Führt ein Geschütz. Gegen die Brüder geht es den Weg jedes Gegners: Angriffsrecht, sichtbare Ziellinie, ein Schuss.
    /// Umgedreht schießt es ohne Ansage auf alles, was den Brüdern feind ist.
    /// </summary>
    internal static class TurretControl
    {
        // Ab hier liegt die Mündung sicher vor dem eigenen Körper, gleich wohin es zeigt.
        private const float MuzzlePx = 26f;
        private const float BulletRadiusPx = 4f;
        private const string BulletSprite = "fx/bullet_small";
        private const string ShotSound = "turret_shot";

        public static void Step(FloorContext c, Prop turret)
        {
            PropState state = turret.State;
            if (state.OffLeft > 0f)
            {
                LoseTarget(c, turret);
            }
            else if (state.AllyLeft > 0f)
            {
                if (state.Plan != null)
                {
                    LoseTarget(c, turret);
                }

                StepAlly(c, turret);
            }
            else
            {
                StepHostile(c, turret);
            }
        }

        private static void StepHostile(FloorContext c, Prop turret)
        {
            PropState state = turret.State;
            TurretDef def = turret.Def.Turret;
            Player target = FindTarget(c, turret);
            if (target == null || state.Plan != null && state.Plan.TargetId != target.Id)
            {
                LoseTarget(c, turret);
                return;
            }

            state.TargetId = target.Id;
            AttackPlan plan = state.Plan;
            if (plan != null && plan.IsDue)
            {
                Fire(c, turret, plan.Direction, isAlly: false);
                AttackDirector.Finish(c, turret.Id);
                state.CooldownLeft = MathF.Max(0f, def.CooldownSeconds - plan.WindupTotal);
                return;
            }

            if (plan == null || !plan.IsLocked)
            {
                float off = Turn(c, turret, target.Pos);
                if (plan != null)
                {
                    AttackDirector.Aim(plan, MuzzleOf(turret), Vec2.FromAngle(state.AimRadians));
                }
                else if (off <= def.LockArcDegrees * MathUtil.DegreesToRadians && state.CooldownLeft <= 0f)
                {
                    Announce(c, turret, target);
                }
            }
        }

        private static void Announce(FloorContext c, Prop turret, Player target)
        {
            TurretDef def = turret.Def.Turret;
            CalmTuning calm = c.Tuning.Calm;
            float windup = MathF.Max(def.LockSeconds, calm.MinTurretWindupSeconds);
            if (!AttackDirector.TryRequest(c, turret.Id, target.Id, AttackRightKind.Ranged, windup + calm.RightPauseSeconds))
            {
                return;
            }

            var plan = new AttackPlan(turret.Id, target.Id, AttackRightKind.Ranged, AttackShape.Line, windup, def.AimFreezeSeconds)
            {
                LengthPx = def.ProjectileRangePx,
                HalfWidthPx = BulletRadiusPx
            };
            AttackDirector.Announce(c, plan, MuzzleOf(turret), Vec2.FromAngle(turret.State.AimRadians));
        }

        private static void StepAlly(FloorContext c, Prop turret)
        {
            PropState state = turret.State;
            Npc target = FindEnemy(c, turret);
            state.TargetId = target == null ? 0 : target.Id;
            if (target != null && Turn(c, turret, target.Pos) <= turret.Def.Turret.LockArcDegrees * MathUtil.DegreesToRadians
                && state.CooldownLeft <= 0f)
            {
                Fire(c, turret, Vec2.FromAngle(state.AimRadians), isAlly: true);
                state.CooldownLeft = turret.Def.Turret.AllyCooldownSeconds;
            }
        }

        private static Player FindTarget(FloorContext c, Prop turret)
        {
            Player nearest = null;
            float best = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                float distance = Vec2.Distance(turret.Body.Center, player.Pos);
                bool isWanted = c.Floor.Alarm.IsActive || c.Floor.Number >= c.Tuning.Alarm.TurretsHostileFromFloor
                    || DeviceSight.IsTrespassing(c.Floor, player);

                // Ein angesagter Schuss gilt weiter diesem Bruder, auch wenn der andere inzwischen näher steht.
                bool isAnnounced = turret.State.Plan != null && turret.State.Plan.TargetId == player.Id;
                if ((distance < best || isAnnounced) && isWanted && DeviceSight.Sees(c, turret, player, turret.Def.Turret.RangePx))
                {
                    nearest = player;
                    best = isAnnounced ? 0f : distance;
                }
            }

            return nearest;
        }

        private static Npc FindEnemy(FloorContext c, Prop turret)
        {
            Npc nearest = null;
            float best = turret.Def.Turret.RangePx;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(turret.Body.Center, npc.Pos);
                if (distance <= best && npc.IsStanding && FactionRules.IsHostileToBrothers(c, npc)
                    && LineOfSight.IsClear(c.Floor, turret.Body.Center, npc.Pos))
                {
                    nearest = npc;
                    best = distance;
                }
            }

            return nearest;
        }

        /// <summary>Dreht das Rohr zum Ziel und gibt zurück, wie viel danach noch fehlt, im Bogenmaß.</summary>
        private static float Turn(FloorContext c, Prop turret, Vec2 target)
        {
            float wanted = (target - turret.Body.Center).Angle;
            float missing = MathUtil.WrapAngle(wanted - turret.State.AimRadians);
            float step = turret.Def.Turret.TurnDegreesPerSecond * MathUtil.DegreesToRadians * c.Dt;
            float turned = MathUtil.Clamp(missing, -step, step);
            turret.State.AimRadians = MathUtil.WrapAngle(turret.State.AimRadians + turned);
            return MathF.Abs(missing - turned);
        }

        private static Vec2 MuzzleOf(Prop turret)
        {
            return turret.Body.Center + Vec2.FromAngle(turret.State.AimRadians) * MuzzlePx;
        }

        private static void LoseTarget(FloorContext c, Prop turret)
        {
            if (turret.State.TargetId != 0 || turret.State.Plan != null)
            {
                turret.State.TargetId = 0;
                AttackDirector.CancelAll(c, turret.Id);
            }
        }

        private static void Fire(FloorContext c, Prop turret, Vec2 direction, bool isAlly)
        {
            TurretDef def = turret.Def.Turret;
            Vec2 muzzle = turret.Body.Center + direction * MuzzlePx;
            if (Collision.FindBulletHit(c.Floor, turret.Body.Center + direction * (MuzzlePx - 1f), muzzle, out _)
                || c.Floor.ProjectileList.Count + c.Floor.NewProjectiles.Count >= c.Tuning.Combat.MaxProjectiles)
            {
                return;
            }

            var bullet = new Projectile(c.Floor.NextId())
            {
                Pos = muzzle,
                PrevPos = muzzle,
                Velocity = direction * (isAlly ? def.AllyProjectileSpeedPxPerSecond : def.ProjectileSpeedPxPerSecond),
                Radius = BulletRadiusPx,
                Sprite = BulletSprite,
                Color = isAlly ? c.Tuning.Feedback.TurretAllyBulletColor : c.Tuning.Feedback.TurretBulletColor
            };
            bullet.State.SourceId = turret.Id;
            bullet.State.Side = isAlly ? SourceSide.Ally : SourceSide.Npc;
            bullet.State.DamageType = DamageType.Kinetic;
            bullet.State.RangeLeft = def.ProjectileRangePx;
            bullet.State.Damage = (def.Damage + def.DamagePerFloor * c.Floor.Number) * (isAlly ? 1f : def.HostileDamageFactor);
            c.Floor.NewProjectiles.Add(bullet);
            c.Emit(new SimEvent(SimEventKind.Sound, turret.Id, pos: muzzle, amount: 1f, key: ShotSound));
        }
    }
}
