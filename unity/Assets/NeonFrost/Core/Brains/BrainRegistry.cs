using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Brains
{
    /// <summary>Nennt alle programmierten Verhalten von Figuren, je Baustein eine Zeile.</summary>
    internal static class BrainRegistry
    {
        public static BlockRegistry<Brain> Create()
        {
            return new BlockRegistry<Brain>(BlockFamily.Brain)
                .Register("brawler", r => new BrawlerBrain(r))
                .Register("shooter", r => new ShooterBrain(r))
                .Register("civilian", r => new CivilianBrain(r))
                .Register("captive", r => new CaptiveBrain(r))
                .Register("service", r => new ServiceBrain(r))
                .Register("pet", r => new PetBrain(r))
                .Register("mercenary", r => new MercenaryBrain(r));
        }
    }
}
