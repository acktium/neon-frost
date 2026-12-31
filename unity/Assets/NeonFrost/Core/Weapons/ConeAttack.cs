using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>
    /// Sprüht Flammen in einem kurzen Kegel. Jede Flamme trifft wenige Figuren und wird mit der Entfernung schwächer; Stahl
    /// und Türen halten stand (ProjectileSystem).
    /// </summary>
    internal sealed class ConeAttack : Attack
    {
        private readonly float spreadDegrees;
        private readonly float speedPxPerSecond;
        private readonly float rangePx;
        private readonly float radiusPx;
        private readonly int maxTargets;
        private readonly float farDamageFactor;
        private readonly string sprite;

        public ConeAttack(FieldReader r)
        {
            spreadDegrees = r.Float("spreadDegrees", 0f, 45f, "Kegel nach jeder Seite");
            speedPxPerSecond = r.Float("speedPxPerSecond", 50f, 1000f, "Tempo der Flammen");
            rangePx = r.Float("rangePx", 50f, 500f, "Reichweite");
            radiusPx = r.Float("radiusPx", 1f, 30f, "Trefferradius einer Flamme");
            maxTargets = r.Int("maxTargets", 1, 10, "getroffene Figuren je Flamme");
            farDamageFactor = r.Float("farDamageFactor", 0f, 1f, "Schadensfaktor am Ende der Reichweite");
            sprite = r.Key("sprite", ContentKinds.Sprites, "Bild der Flamme");
        }

        public override float RangePx => rangePx;

        public override AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds, float lockSeconds)
        {
            return new AttackPlan(sourceId, targetId, AttackRightKind.Ranged, AttackShape.Line, windupSeconds, lockSeconds)
            {
                LengthPx = rangePx,
                HalfWidthPx = radiusPx,
                HalfAngle = spreadDegrees * MathUtil.DegreesToRadians
            };
        }

        public override void Execute(FloorContext c, in AttackUse use)
        {
            Vec2 direction = use.Plan == null ? use.Direction : use.Plan.Direction;
            Vec2 muzzle = use.Plan == null ? Muzzle.Find(c, use.Origin, direction) : use.Plan.Origin;
            if (Launcher.HasRoom(c))
            {
                float spread = spreadDegrees * MathUtil.DegreesToRadians;
                float speed = speedPxPerSecond * c.Combat.Range(c.Tuning.Combat.ConeSpeedMinFactor, c.Tuning.Combat.ConeSpeedMaxFactor);
                Vec2 velocity = direction.Rotate(c.Combat.Range(-spread, spread)) * speed;
                ProjectileState state = Launcher.Launch(c, use, muzzle, velocity, radiusPx, rangePx, sprite).State;
                state.TargetsLeft = maxTargets;
                state.FarDamageFactor = farDamageFactor;
                state.IsFlame = true;
            }

            Launcher.ReportShot(c, use, muzzle, direction);
        }
    }
}
