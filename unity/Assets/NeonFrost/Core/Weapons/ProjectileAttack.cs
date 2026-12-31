using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Weapons
{
    /// <summary>Verschießt fliegende Geschosse: Pistole, Schrot, Rakete, Sägeblatt.</summary>
    internal sealed class ProjectileAttack : Attack
    {
        private readonly int projectilesPerShot;
        private readonly float spreadDegrees;
        private readonly float speedPxPerSecond;
        private readonly float rangePx;
        private readonly float radiusPx;
        private readonly int bounces;
        private readonly bool piercesActors;
        private readonly float minSpeedFactor;
        private readonly float maxSpeedFactor;
        private readonly float spinUpSeconds;
        private readonly float chargeSpeedFactor;
        private readonly string sprite;

        public ProjectileAttack(FieldReader r)
        {
            projectilesPerShot = r.Int("projectilesPerShot", 1, 12, "Geschosse je Schuss");
            spreadDegrees = r.Float("spreadDegrees", 0f, 45f, "Streuung nach jeder Seite");
            speedPxPerSecond = r.Float("speedPxPerSecond", 50f, 2000f, "Geschosstempo");
            rangePx = r.Float("rangePx", 50f, 2000f, "Flugweite");
            radiusPx = r.Float("radiusPx", 1f, 20f, "Trefferradius des Geschosses");
            bounces = r.IntOr("bounces", 0, 10, 0, "Abpraller an Wänden");
            piercesActors = r.BoolOr("piercesActors", false, "fliegt durch getroffene Figuren weiter");
            minSpeedFactor = r.FloatOr("minSpeedFactor", 0.5f, 1f, 1f, "langsamstes Geschoss als Faktor auf das Tempo");
            maxSpeedFactor = r.FloatOr("maxSpeedFactor", 1f, 2f, 1f, "schnellstes Geschoss als Faktor auf das Tempo");
            spinUpSeconds = r.FloatOr("spinUpSeconds", 0f, 2f, 0f, "Anlauf vor dem ersten Schuss");
            chargeSpeedFactor = r.FloatOr("chargeSpeedFactor", 0.1f, 1f, 1f, "Tempofaktor des Trägers beim Anlaufen und Feuern");
            sprite = r.Key("sprite", ContentKinds.Sprites, "Bild des Geschosses");
        }

        public override float ChargeSeconds => spinUpSeconds;
        public override float ChargeSpeedFactor => chargeSpeedFactor;
        public override float RangePx => rangePx;

        public override AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds, float lockSeconds)
        {
            return new AttackPlan(sourceId, targetId, AttackRightKind.Ranged, AttackShape.Line, windupSeconds, lockSeconds)
            {
                LengthPx = shot == null ? rangePx : shot.ProjectileRangePx,
                HalfWidthPx = radiusPx,
                HalfAngle = (shot == null ? spreadDegrees : shot.SpreadDegrees) * MathUtil.DegreesToRadians
            };
        }

        public override void Execute(FloorContext c, in AttackUse use)
        {
            Vec2 direction = use.Plan == null ? use.Direction : use.Plan.Direction;
            Vec2 muzzle = use.Plan == null ? Muzzle.Find(c, use.Origin, direction) : use.Plan.Origin;
            int count = use.Shot == null ? projectilesPerShot : use.Shot.ProjectilesPerShot;
            float spread = (use.Shot == null ? spreadDegrees : use.Shot.SpreadDegrees) * MathUtil.DegreesToRadians;
            for (int i = 0; i < count && Launcher.HasRoom(c); i++)
            {
                Add(c, use, muzzle, direction.Rotate(c.Combat.Range(-spread, spread)));
            }

            Launcher.ReportShot(c, use, muzzle, direction);
        }

        private void Add(FloorContext c, in AttackUse use, Vec2 muzzle, Vec2 direction)
        {
            float speed = use.Shot == null
                ? speedPxPerSecond * c.Combat.Range(minSpeedFactor, maxSpeedFactor)
                : use.Shot.ProjectileSpeedPxPerSecond;
            float range = use.Shot == null ? rangePx : use.Shot.ProjectileRangePx;
            ProjectileState state = Launcher.Launch(c, use, muzzle, direction * speed, radiusPx, range, sprite).State;
            state.BouncesLeft = bounces > 0 ? bounces : use.ExtraBounces;
            state.TargetsLeft = piercesActors ? int.MaxValue : 1;
        }
    }

    /// <summary>Sucht, wo ein Geschoss die Waffe verlässt.</summary>
    internal static class Muzzle
    {
        /// <summary>Ein Stück vor der Figur; steht dort oder davor eine Wand, direkt an der Figur, damit nichts hindurchschießt.</summary>
        public static Vec2 Find(FloorContext c, Vec2 origin, Vec2 direction)
        {
            Vec2 muzzle = origin + direction * c.Tuning.Player.MuzzleOffsetPx;
            return Collision.FindBulletHit(c.Floor, origin, muzzle, out _) ? origin : muzzle;
        }
    }
}
