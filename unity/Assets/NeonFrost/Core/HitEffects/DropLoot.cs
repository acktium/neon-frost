using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>Lässt am Einschlag manchmal einen Fund liegen, jeden aus der Liste gleich oft.</summary>
    internal sealed class DropLoot : HitEffect
    {
        private readonly float chance;
        private readonly IReadOnlyList<string> items;

        public DropLoot(FieldReader r)
        {
            chance = r.Float("chance", 0f, 1f, "Anteil der Einschläge mit Fund");
            items = r.KeyList("items", ContentKinds.Pickups, 1, 20, "mögliche Funde, gleich wahrscheinlich");
        }

        public override void Apply(FloorContext c, in HitEffectInput input)
        {
            if (c.Loot.Chance(chance))
            {
                LootRolls.DropFree(c, items[c.Loot.RangeInt(0, items.Count)], input.Pos);
            }
        }
    }
}
