using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Macht auf späten Ebenen einige Gegner ohne Affix zu Elite, je mehr Implantate die Brüder tragen. Die Karten bringen
    /// ihren festen Anteil schon mit.
    /// </summary>
    internal static class LateElites
    {
        /// <summary>Affixe einer Figur der Karte: ihre eigenen oder das eine, das sie hier dazubekommt.</summary>
        public static IReadOnlyList<string> AffixesOf(FloorContext c, LevelSpawn spawn)
        {
            EnemyTuning tuning = c.Tuning.Enemies;
            if (c.Floor.Number < tuning.EliteLateFloor || spawn.Affixes.Count > 0 || spawn.Role != SpawnRole.None
                || spawn.HasArmorPlates || !c.Content.Enemies.Contains(spawn.Kind) || !c.Content.Enemies[spawn.Kind].CanBeElite)
            {
                return spawn.Affixes;
            }

            // Ohne Implantate kein Wurf: Dann bleibt der Zufall der Ebene, wie er war.
            float chance = tuning.EliteChancePerMod * Spawner.AverageMods(c);
            return chance > 0f && c.World.Chance(chance)
                ? new[] { c.World.Pick(tuning.EliteLateAffixes) } : spawn.Affixes;
        }
    }
}
