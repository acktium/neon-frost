using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>Nennt alle programmierten Zusatzwirkungen, je Baustein eine Zeile.</summary>
    internal static class HitEffectRegistry
    {
        public static BlockRegistry<HitEffect> Create()
        {
            return new BlockRegistry<HitEffect>(BlockFamily.HitEffect)
                .Register("stun", r => new Stun(r))
                .Register("chill", r => new Chill(r))
                .Register("freeze", r => new Freeze(r))
                .Register("sleep", r => new Sleep(r))
                .Register("burn", r => new Burn(r))
                .Register("lifesteal", r => new Lifesteal(r))
                .Register("explode", r => new Explode(r))
                .Register("drop_loot", r => new DropLoot(r))
                .Register("breach", r => new Breach(r));
        }
    }
}
