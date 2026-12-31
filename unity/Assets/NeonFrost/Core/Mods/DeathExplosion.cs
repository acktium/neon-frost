using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Explodiert beim Tod.</summary>
    internal sealed class DeathExplosion : Passive
    {
        private readonly float radiusPx;
        private readonly float damage;

        public DeathExplosion(FieldReader r)
        {
            radiusPx = r.Float("radiusPx", 10f, 300f, "Radius");
            damage = r.Float("damage", 1f, 200f, "Explosivschaden");
        }

        public override void AfterDeath(FloorContext c, Npc owner, PassiveSlot slot)
        {
            ZoneService.Explode(c, new BlastRequest
            {
                Pos = owner.Pos,
                Radius = radiusPx,
                Damage = damage,
                SourceId = owner.Id,
                Side = AbilityHit.SideOf(owner)
            });
        }
    }
}
