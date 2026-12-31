using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Böllerwurf: eine abprallende Sprengladung in Blickrichtung.</summary>
    internal sealed class ThrowCharge : Ability, IThrownEffect
    {
        private readonly float damage;
        private readonly float radiusPx;
        private readonly float speedPxPerSecond;
        private readonly float flightSeconds;
        private readonly int bounces;
        private readonly float projectileRadiusPx;

        public ThrowCharge(FieldReader r)
        {
            damage = r.Float("damage", 1f, 300f, "Explosivschaden");
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius der Explosion");
            speedPxPerSecond = r.Float("speedPxPerSecond", 50f, 1000f, "Wurftempo");
            flightSeconds = r.Float("flightSeconds", 0.1f, 5f, "Zeit bis zur Zündung");
            bounces = r.Int("bounces", 0, 10, "Abpraller");
            projectileRadiusPx = r.Float("projectileRadiusPx", 1f, 20f, "Trefferradius der Ladung");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            Throwing.Throw(c, player, this, new ThrowSpec
            {
                Direction = player.Facing,
                SpeedPxPerSecond = speedPxPerSecond,
                FlightSeconds = flightSeconds,
                Bounces = bounces,
                RadiusPx = projectileRadiusPx,
                Color = c.Tuning.Feedback.ThrowExplosiveColor
            });
            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, pos: player.Pos, dir: player.Facing, amount: radiusPx,
                key: player.Class.Id));
        }

        public void Land(FloorContext c, Player thrower, Vec2 pos)
        {
            Throwing.Explode(c, thrower, pos, radiusPx, damage);
        }
    }
}
