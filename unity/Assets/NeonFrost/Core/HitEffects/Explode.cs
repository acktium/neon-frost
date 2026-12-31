using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>
    /// Zündet am Einschlag eine Explosion mit dem Waffenschaden in der Mitte. Der direkte Treffer entfällt dafür, sonst zählte
    /// er doppelt.
    /// </summary>
    internal sealed class Explode : HitEffect
    {
        private readonly float radiusPx;
        private readonly float tileDamageChance;

        public Explode(FieldReader r)
        {
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius der Explosion");
            tileDamageChance = r.FloatOr("tileDamageChance", 0f, 1f, 1f, "Anteil der Explosionen, die Wände und Türen beschädigen");
        }

        public override bool ReplacesHitDamage => true;

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            float radius = c.Floor.FindActor(input.SourceId) is Player player
                ? PlayerStats.Of(c, player, Stat.ExplosionRadius, radiusPx)
                : radiusPx;
            ZoneService.Explode(c, new BlastRequest
            {
                Pos = input.Pos,
                Radius = radius,
                Damage = input.Damage,
                SourceId = input.SourceId,
                Side = input.Side,
                Weapon = input.Weapon,
                AmbushFactor = input.AmbushFactor,
                SparesTiles = tileDamageChance < 1f && !c.Combat.Chance(tileDamageChance)
            });
        }
    }
}
