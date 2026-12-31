using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Brains.BossAttacks
{
    /// <summary>Nennt alle programmierten Bossangriffe, je Baustein eine Zeile.</summary>
    internal static class BossAttackRegistry
    {
        public static BlockRegistry<BossAttack> Create()
        {
            return new BlockRegistry<BossAttack>(BlockFamily.BossAttack)
                .Register("charge", r => new ChargeAttack(r))
                .Register("chain_pull", r => new ChainPullAttack(r))
                .Register("stomp", r => new StompAttack(r))
                .Register("bullet_ring", r => new BulletRingAttack(r))
                .Register("bullet_spiral", r => new BulletSpiralAttack(r))
                .Register("mortar", r => new MortarAttack(r))
                .Register("laser_sweep", r => new LaserSweepAttack(r))
                .Register("bomb_carpet", r => new BombCarpetAttack(r));
        }
    }
}
