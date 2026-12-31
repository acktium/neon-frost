using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>Splittergranate: fliegt, prallt ab, explodiert.</summary>
    internal sealed class ThrowExplosive : ItemUse, IThrownEffect
    {
        private readonly float damage;
        private readonly float radiusPx;
        private readonly float throwSpeedPxPerSecond;
        private readonly float flightSeconds;
        private readonly int bounces;

        public ThrowExplosive(FieldReader r)
        {
            damage = r.Float("damage", 1f, 300f, "Explosivschaden");
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius der Explosion");
            throwSpeedPxPerSecond = r.Float("throwSpeedPxPerSecond", 50f, 1000f, "Wurftempo");
            flightSeconds = r.Float("flightSeconds", 0.1f, 5f, "Flugzeit bis zur Zündung");
            bounces = r.Int("bounces", 0, 10, "Abpraller");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            ItemThrow.Execute(c, player, this, throwSpeedPxPerSecond, flightSeconds, bounces, c.Tuning.Feedback.ThrowExplosiveColor);
        }

        public void Land(FloorContext c, Player thrower, Vec2 pos)
        {
            Throwing.Explode(c, thrower, pos, radiusPx, damage);
        }
    }
}
