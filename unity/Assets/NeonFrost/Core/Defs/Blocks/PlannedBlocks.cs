using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Defs.Blocks
{
    /// <summary>
    /// Beantwortet Fragen nach erlaubten Bausteinen aus der Liste der geplanten Typen, solange sie nicht programmiert sind.
    /// Die Liste ist aus dem abgeleitet, was Waffen, Klassen, Items, Implantate, Gegner und Bosse der Vorlage tun.
    /// </summary>
    public sealed class PlannedBlocks : IBlockCatalog
    {
        /// <summary>Alle geplanten Bausteine einer Familie mit Zweck und Feldern.</summary>
        public static IReadOnlyList<PlannedBlock> Of(BlockFamily family)
        {
            switch (family)
            {
                case BlockFamily.Attack:
                    return PlannedAttacks.All;
                case BlockFamily.HitEffect:
                    return PlannedHitEffects.All;
                case BlockFamily.Ability:
                    return PlannedAbilities.All;
                case BlockFamily.ItemUse:
                    return PlannedItemUses.All;
                case BlockFamily.Objective:
                    return PlannedObjectives.All;
                case BlockFamily.Brain:
                    return PlannedBrains.All;
                case BlockFamily.BossAttack:
                    return PlannedBossAttacks.All;
                case BlockFamily.Passive:
                    return PlannedPassives.All;
                default:
                    throw new ArgumentOutOfRangeException(nameof(family));
            }
        }

        public IReadOnlyList<string> TypeNames(BlockFamily family)
        {
            var names = new List<string>();
            foreach (PlannedBlock block in Of(family))
            {
                names.Add(block.TypeName);
            }

            return names;
        }

        public BlockCheck FindCheck(BlockFamily family, string typeName)
        {
            foreach (PlannedBlock block in Of(family))
            {
                if (block.TypeName == typeName)
                {
                    return block.Check;
                }
            }

            return null;
        }
    }
}
