using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Wer den Träger im Nahkampf trifft, bekommt einen Schock und ist kurz betäubt.</summary>
    internal sealed class Thorns : Passive
    {
        private readonly float damage;

        public Thorns(FieldReader r)
        {
            damage = r.Float("damage", 1f, 100f, "Schockschaden");
        }

        public override void AfterHitTaken(FloorContext c, Actor owner, PassiveSlot slot, in HitRequest request, in HitResult result)
        {
            Actor attacker = c.Floor.FindActor(request.SourceId);
            if (!result.IsApplied || (request.Flags & HitFlags.Melee) == 0 || attacker == null || attacker.Id == owner.Id)
            {
                return;
            }

            Vec2 offset = attacker.Pos - owner.Pos;
            AbilityHit.Apply(c, attacker, new HitRequest
            {
                SourceId = owner.Id,
                Side = AbilityHit.SideOf(owner),
                Damage = damage,
                Type = DamageType.Shock,
                Pos = attacker.Pos,
                Direction = offset.LengthSquared > 0f ? offset.Normalized : Vec2.Zero
            });
        }
    }
}
