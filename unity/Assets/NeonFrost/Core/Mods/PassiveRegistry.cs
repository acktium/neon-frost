using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Registry;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Nennt alle programmierten Dauerwirkungen, je Baustein eine Zeile. Klassen, Implantate und Elite-Affixe benutzen
    /// dieselbe Liste.
    /// </summary>
    internal static class PassiveRegistry
    {
        public static BlockRegistry<Passive> Create()
        {
            return new BlockRegistry<Passive>(BlockFamily.Passive)
                .Register("stat_factor", r => new StatFactor(r))
                .Register("max_health", r => new MaxHealth(r))
                .Register("crit", r => new Crit(r))
                .Register("kill_heal", r => new KillHeal(r))
                .Register("free_shot", r => new FreeShot(r))
                .Register("bouncing_bullets", r => new BouncingBullets(r))
                .Register("regenerate", r => new Regenerate(r))
                .Register("kill_explosion", r => new KillExplosion(r))
                .Register("frost_hits", r => new FrostHits(r))
                .Register("second_life", r => new SecondLife(r))
                .Register("low_health_rage", r => new LowHealthRage(r))
                .Register("companion_drone", r => new CompanionDrone(r))
                .Register("thorns", r => new Thorns(r))
                .Register("deflecting_roll", r => new DeflectingRoll(r))
                .Register("shield_emitter", r => new ShieldEmitter(r))
                .Register("brother_bond", r => new BrotherBond(r))
                .Register("fast_hacking", r => new FastHacking(r))
                .Register("enemy_sense", r => new EnemySense(r))
                .Register("silent_steps", r => new SilentSteps(r))
                .Register("ambusher", r => new Ambusher(r))
                .Register("own_fire_immunity", r => new OwnFireImmunity(r))
                .Register("armor_skin", r => new ArmorSkin(r))
                .Register("near_invisible", r => new NearInvisible(r))
                .Register("leaper", r => new Leaper(r))
                .Register("fire_attacks", r => new FireAttacks(r))
                .Register("chill_attacks", r => new ChillAttacks(r))
                .Register("death_explosion", r => new DeathExplosion(r))
                .Register("death_frost", r => new DeathFrost(r))
                .Register("drain", r => new Drain(r));
        }
    }
}
