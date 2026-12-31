using System;
using System.Collections.Generic;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Brains.BossAttacks;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.HitEffects;
using NeonFrost.Core.Items;
using NeonFrost.Core.Mods;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Registry
{
    /// <summary>Hält die fertigen Bausteine einer Waffe.</summary>
    internal sealed class WeaponBlocks
    {
        public WeaponBlocks(Attack attack, IReadOnlyList<HitEffect> onHit, IReadOnlyList<HitEffect> onImpact, bool isProgrammed)
        {
            Attack = attack;
            OnHit = onHit;
            OnImpact = onImpact;
            IsProgrammed = isProgrammed;
        }

        /// <summary>null, solange das Waffenverhalten nur geplant ist.</summary>
        public Attack Attack { get; }

        public IReadOnlyList<HitEffect> OnHit { get; }
        public IReadOnlyList<HitEffect> OnImpact { get; }

        /// <summary>
        /// Wahr, wenn Verhalten und alle Wirkungen programmiert sind. Sonst feuert die Waffe nicht und fällt nie als
        /// Beute.
        /// </summary>
        public bool IsProgrammed { get; }
    }

    /// <summary>
    /// Hält alle programmierten Bausteine zu den Inhalten einer ContentDb, einmal gebaut und danach unveränderlich.
    /// null heißt überall: Der Baustein ist noch nicht programmiert. Das ist nie ein Grund für ein Ersatzverhalten.
    /// </summary>
    internal sealed class BlockLibrary
    {
        private readonly GameBlocks blocks = new GameBlocks();
        private readonly Dictionary<string, WeaponBlocks> weapons = new Dictionary<string, WeaponBlocks>(StringComparer.Ordinal);
        private readonly Dictionary<string, Brain> brains = new Dictionary<string, Brain>(StringComparer.Ordinal);
        private readonly Dictionary<string, Ability> abilities = new Dictionary<string, Ability>(StringComparer.Ordinal);
        private readonly Dictionary<string, ItemUse> items = new Dictionary<string, ItemUse>(StringComparer.Ordinal);
        private readonly Dictionary<string, ObjectiveGoal> goals = new Dictionary<string, ObjectiveGoal>(StringComparer.Ordinal);
        private readonly Dictionary<BlockSpec, BossAttack> bossAttacks = new Dictionary<BlockSpec, BossAttack>();
        private readonly Dictionary<BlockSpec, Passive> passives = new Dictionary<BlockSpec, Passive>();

        public BlockLibrary(ContentDb content)
        {
            foreach (WeaponDef weapon in content.Weapons.All)
            {
                weapons.Add(weapon.Id, BuildWeapon(weapon));
            }

            foreach (EnemyDef enemy in content.Enemies.All)
            {
                brains.Add(enemy.Id, blocks.Brains.CreateOrNull(enemy.Brain));
            }

            foreach (ItemDef item in content.Items.All)
            {
                items.Add(item.Id, blocks.ItemUses.CreateOrNull(item.Use));
            }

            foreach (ObjectiveDef objective in content.Objectives.All)
            {
                goals.Add(objective.Id, blocks.Objectives.CreateOrNull(objective.Goal));
            }

            foreach (ClassDef classDef in content.Classes.All)
            {
                abilities.Add(classDef.Id, blocks.Abilities.CreateOrNull(classDef.Ability));
                AddPassives(classDef.Passives);
            }

            foreach (ModDef mod in content.Mods.All)
            {
                AddPassives(mod.Passives);
            }

            foreach (AffixDef affix in content.Affixes.All)
            {
                AddPassives(affix.Passives);
            }

            foreach (BossDef boss in content.Bosses.All)
            {
                // Kein Baustein aus der Familie: Den Ablauf eines Bosses führt BossBrain.
                brains.Add(boss.Id, null);
                foreach (BlockSpec answer in boss.RollAnswer)
                {
                    bossAttacks.Add(answer, blocks.BossAttacks.CreateOrNull(answer));
                }

                foreach (BossPhaseDef phase in boss.Phases)
                {
                    foreach (BlockSpec attack in phase.Attacks)
                    {
                        bossAttacks.Add(attack, blocks.BossAttacks.CreateOrNull(attack));
                    }
                }
            }
        }

        public WeaponBlocks Weapon(string weapon)
        {
            return weapons[weapon];
        }

        /// <summary>Verhalten einer Figur aus enemies. Bosse haben keines (null): Ihr Ablauf steht in BossBrain.</summary>
        public Brain Brain(string enemy)
        {
            return brains[enemy];
        }

        public Ability Ability(string classId)
        {
            return abilities[classId];
        }

        public ItemUse Item(string item)
        {
            return items[item];
        }

        public ObjectiveGoal Goal(string objective)
        {
            return goals[objective];
        }

        public BossAttack BossAttack(BlockSpec spec)
        {
            return bossAttacks[spec];
        }

        public Passive Passive(BlockSpec spec)
        {
            return passives[spec];
        }

        /// <summary>Darf dieser Fund erscheinen? Waffen, Items und Implantate mit nur geplantem Baustein nie.</summary>
        public bool CanAppear(ContentDb content, string pickup)
        {
            if (content.Weapons.Contains(pickup))
            {
                return Weapon(pickup).IsProgrammed;
            }

            return !content.Items.Contains(pickup) || Item(pickup) != null;
        }

        /// <summary>Darf dieses Implantat angeboten werden oder fallen? Nur, wenn alle seine Wirkungen programmiert sind.</summary>
        public bool CanOffer(ModDef mod)
        {
            foreach (BlockSpec spec in mod.Passives)
            {
                if (Passive(spec) == null)
                {
                    return false;
                }
            }

            return true;
        }

        private WeaponBlocks BuildWeapon(WeaponDef weapon)
        {
            Attack attack = blocks.Attacks.CreateOrNull(weapon.Behavior);
            bool isProgrammed = attack != null;
            IReadOnlyList<HitEffect> onHit = BuildEffects(weapon.OnHit, ref isProgrammed);
            IReadOnlyList<HitEffect> onImpact = BuildEffects(weapon.OnImpact, ref isProgrammed);
            return new WeaponBlocks(attack, onHit, onImpact, isProgrammed);
        }

        private IReadOnlyList<HitEffect> BuildEffects(IReadOnlyList<BlockSpec> specs, ref bool isProgrammed)
        {
            var result = new List<HitEffect>();
            foreach (BlockSpec spec in specs)
            {
                HitEffect effect = blocks.HitEffects.CreateOrNull(spec);
                if (effect == null)
                {
                    isProgrammed = false;
                }
                else
                {
                    result.Add(effect);
                }
            }

            return result;
        }

        private void AddPassives(IReadOnlyList<BlockSpec> specs)
        {
            foreach (BlockSpec spec in specs)
            {
                passives.Add(spec, blocks.Passives.CreateOrNull(spec));
            }
        }
    }
}
