using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>
    /// Wirft eine Granate im Bogen: Sie fliegt über Figuren hinweg, prallt von Wänden ab und zündet nach fester Zeit. Was
    /// dann geschieht, steht unter onImpact.
    /// </summary>
    internal sealed class LobAttack : Attack
    {
        private readonly float speedPxPerSecond;
        private readonly float spreadDegrees;
        private readonly float flightSeconds;
        private readonly int bounces;
        private readonly float radiusPx;
        private readonly string sprite;

        public LobAttack(FieldReader r)
        {
            speedPxPerSecond = r.Float("speedPxPerSecond", 50f, 1000f, "Wurftempo");
            spreadDegrees = r.Float("spreadDegrees", 0f, 45f, "Streuung nach jeder Seite");
            flightSeconds = r.Float("flightSeconds", 0.1f, 5f, "Zeit bis zur Zündung");
            bounces = r.Int("bounces", 0, 10, "Abpraller, bevor sie sofort zündet");
            radiusPx = r.Float("radiusPx", 1f, 20f, "Trefferradius der Granate");
            sprite = r.Key("sprite", ContentKinds.Sprites, "Bild der Granate");
        }

        /// <summary>Wurfweite ohne Luftwiderstand; wirklich landet die Granate etwas früher.</summary>
        public override float RangePx => speedPxPerSecond * flightSeconds;

        public override AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds, float lockSeconds)
        {
            return new AttackPlan(sourceId, targetId, AttackRightKind.Ranged, AttackShape.Line, windupSeconds, lockSeconds)
            {
                LengthPx = RangePx,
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
                Vec2 velocity = direction.Rotate(c.Combat.Range(-spread, spread)) * speedPxPerSecond;
                ProjectileState state = Launcher.Launch(c, use, muzzle, velocity, radiusPx, float.MaxValue, sprite).State;
                state.BouncesLeft = bounces;
                state.FuseLeft = flightSeconds;
                state.FuseTotal = flightSeconds;
                state.IsLobbed = true;
            }

            Launcher.ReportShot(c, use, muzzle, direction);
        }
    }
}
