using System;
using System.Collections.Generic;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Brains.BossAttacks;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.HitEffects;
using NeonFrost.Core.Items;
using NeonFrost.Core.Mods;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Registry
{
    /// <summary>
    /// Kennt alle Bausteine des Spiels: zuerst die programmierten aus den Registries, danach die geplanten aus PlannedBlocks.
    /// Inhalte mit geplanten Bausteinen laden also; benutzt werden sie erst, wenn der Baustein programmiert ist.
    /// </summary>
    public sealed class GameBlocks : IBlockCatalog
    {
        private readonly PlannedBlocks planned = new PlannedBlocks();

        internal BlockRegistry<Attack> Attacks { get; } = AttackRegistry.Create();
        internal BlockRegistry<HitEffect> HitEffects { get; } = HitEffectRegistry.Create();
        internal BlockRegistry<Ability> Abilities { get; } = AbilityRegistry.Create();
        internal BlockRegistry<ItemUse> ItemUses { get; } = ItemUseRegistry.Create();
        internal BlockRegistry<ObjectiveGoal> Objectives { get; } = ObjectiveRegistry.Create();
        internal BlockRegistry<Brain> Brains { get; } = BrainRegistry.Create();
        internal BlockRegistry<BossAttack> BossAttacks { get; } = BossAttackRegistry.Create();
        internal BlockRegistry<Passive> Passives { get; } = PassiveRegistry.Create();

        public IReadOnlyList<string> TypeNames(BlockFamily family)
        {
            var names = new List<string>(RegistryOf(family).TypeNames);
            names.AddRange(planned.TypeNames(family));
            return names;
        }

        public BlockCheck FindCheck(BlockFamily family, string typeName)
        {
            IBlockRegistry registry = RegistryOf(family);
            return registry.Contains(typeName) ? reader => registry.Check(typeName, reader) : planned.FindCheck(family, typeName);
        }

        /// <summary>Ist dieser Baustein programmiert? Falsch heißt: nur geplant.</summary>
        public bool IsProgrammed(BlockFamily family, string typeName)
        {
            return RegistryOf(family).Contains(typeName);
        }

        internal IBlockRegistry RegistryOf(BlockFamily family)
        {
            switch (family)
            {
                case BlockFamily.Attack:
                    return Attacks;
                case BlockFamily.HitEffect:
                    return HitEffects;
                case BlockFamily.Ability:
                    return Abilities;
                case BlockFamily.ItemUse:
                    return ItemUses;
                case BlockFamily.Objective:
                    return Objectives;
                case BlockFamily.Brain:
                    return Brains;
                case BlockFamily.BossAttack:
                    return BossAttacks;
                case BlockFamily.Passive:
                    return Passives;
                default:
                    throw new ArgumentOutOfRangeException(nameof(family));
            }
        }
    }
}
