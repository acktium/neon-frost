using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Eigenes Feuer schadet nicht: weder der Teppich noch der Brand, den der Träger selbst gelegt hat.</summary>
    internal sealed class OwnFireImmunity : Passive
    {
        public OwnFireImmunity(FieldReader r)
        {
        }

        public override bool Blocks(Actor owner, PassiveSlot slot, in HitRequest request)
        {
            return request.Type == DamageType.Fire && request.SourceId == owner.Id;
        }
    }
}
