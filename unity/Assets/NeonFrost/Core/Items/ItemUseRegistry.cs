using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Items
{
    /// <summary>Nennt alle programmierten Item-Wirkungen, je Baustein eine Zeile.</summary>
    internal static class ItemUseRegistry
    {
        public static BlockRegistry<ItemUse> Create()
        {
            return new BlockRegistry<ItemUse>(BlockFamily.ItemUse)
                .Register("heal", r => new HealUse(r))
                .Register("mulled_wine", r => new MulledWine(r))
                .Register("stimulate", r => new Stimulate(r))
                .Register("add_shield", r => new AddShield(r))
                .Register("unlock", _ => new UnlockUse())
                .Register("throw_explosive", r => new ThrowExplosive(r))
                .Register("throw_emp", r => new ThrowEmp(r))
                .Register("throw_fire", r => new ThrowFire(r));
        }
    }
}
