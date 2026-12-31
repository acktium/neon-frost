using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Lässt für einen Bruder allein überzählige Straßenfeinde weg (tuning/enemies, soloStreet). Wachen in Räumen, Gangs,
    /// Zielpersonen und alle, die etwas bei sich tragen, bleiben stehen: An ihnen hängen Aufträge und Beute.
    /// </summary>
    internal static class SoloPopulation
    {
        private static readonly IReadOnlyList<LevelSpawn> Nobody = new LevelSpawn[0];

        /// <summary>Wer auf dieser Ebene nicht aufgestellt wird; zu zweit niemand.</summary>
        public static IReadOnlyList<LevelSpawn> LeftOut(FloorContext c)
        {
            if (!c.Run.IsSolo)
            {
                return Nobody;
            }

            SoloStreetTuning tuning = c.Tuning.Enemies.SoloStreet;
            int tooMany = -(int)MathF.Floor(tuning.Foes + tuning.FoesPerFloor * c.Floor.Number);
            var street = new List<LevelSpawn>();
            foreach (LevelSpawn spawn in c.Floor.Level.Spawns)
            {
                if (!c.Content.Enemies.Contains(spawn.Kind) || !c.Content.Enemies[spawn.Kind].CanBeElite
                    || spawn.Group.Length > 0)
                {
                    continue;
                }

                // Wer eine Aufgabe hat, zählt mit, bleibt aber immer stehen.
                tooMany++;
                if (spawn.Role == SpawnRole.None && spawn.Room < 0 && spawn.Tag.Length == 0 && spawn.Drops.Length == 0)
                {
                    street.Add(spawn);
                }
            }

            var leftOut = new List<LevelSpawn>();
            if (tooMany > 0)
            {
                c.Outfit.Shuffle(street);
            }

            for (int i = 0; i < street.Count && leftOut.Count < tooMany; i++)
            {
                if (CountOf(c.Floor.Level.Spawns, street[i].Kind) - CountOf(leftOut, street[i].Kind)
                    > KeptOf(tuning, street[i].Kind, c.Floor.Number))
                {
                    leftOut.Add(street[i]);
                }
            }

            return leftOut;
        }

        public static bool Contains(IReadOnlyList<LevelSpawn> spawns, LevelSpawn wanted)
        {
            for (int i = 0; i < spawns.Count; i++)
            {
                if (spawns[i] == wanted)
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountOf(IReadOnlyList<LevelSpawn> spawns, string kind)
        {
            int count = 0;
            for (int i = 0; i < spawns.Count; i++)
            {
                count += spawns[i].Kind == kind ? 1 : 0;
            }

            return count;
        }

        private static int KeptOf(SoloStreetTuning tuning, string kind, int floor)
        {
            int kept = 0;
            foreach (SoloKeepDef keep in tuning.Keep)
            {
                kept = keep.Kind == kind && floor >= keep.FromFloor ? System.Math.Max(kept, keep.Count) : kept;
            }

            return kept;
        }
    }
}
