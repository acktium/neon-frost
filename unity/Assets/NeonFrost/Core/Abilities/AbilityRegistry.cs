using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Nennt alle Klassenfähigkeiten. Eine neue Zeile hier macht einen neuen Baustein in JSON verfügbar.</summary>
    internal static class AbilityRegistry
    {
        public static BlockRegistry<Ability> Create()
        {
            return new BlockRegistry<Ability>(BlockFamily.Ability)
                .Register("dash", r => new Dash(r))
                .Register("hack", r => new Hack(r))
                .Register("charge", r => new Charge(r))
                .Register("heal_cloud", r => new HealCloud(r))
                .Register("cloak", r => new Cloak(r))
                .Register("throw_charge", r => new ThrowCharge(r))
                .Register("gifts", r => new Gifts(r));
        }
    }
}
