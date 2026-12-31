using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Weapons
{
    /// <summary>Nennt alle programmierten Waffenverhalten, je Baustein eine Zeile.</summary>
    internal static class AttackRegistry
    {
        public static BlockRegistry<Attack> Create()
        {
            return new BlockRegistry<Attack>(BlockFamily.Attack)
                .Register("projectile", r => new ProjectileAttack(r))
                .Register("melee_arc", r => new MeleeArcAttack(r))
                .Register("beam", r => new BeamAttack(r))
                .Register("chain", r => new ChainAttack(r))
                .Register("cone", r => new ConeAttack(r))
                .Register("lob", r => new LobAttack(r))
                .Register("melee_saw", r => new MeleeSawAttack(r));
        }
    }
}
