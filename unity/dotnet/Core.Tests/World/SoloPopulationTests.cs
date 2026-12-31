using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft auf allen Karten, wer fehlt, wenn nur ein Bruder spielt: nur überzählige Straßenfeinde.</summary>
    public sealed class SoloPopulationTests
    {
        [Test]
        public void OnlySurplusStreetFoesAreLeftOut()
        {
            ContentDb content = TestContent.Real;
            SoloStreetTuning tuning = content.Tuning.Enemies.SoloStreet;
            int missing = 0;
            foreach (LevelDef level in content.Levels.All)
            {
                var setup = new RunSetup(7, "runner", "", startFloor: level.Floor, level: level.Id);
                FloorState floor = GameSession.StartRun(content, setup).Floor;
                var present = new HashSet<string>(floor.Npcs.Select(npc => npc.Origin.Key));
                List<LevelSpawn> gone = level.Spawns.Where(spawn => !present.Contains(spawn.Id)).ToList();
                missing += gone.Count;
                Assert.That(gone.All(spawn => content.Enemies[spawn.Kind].CanBeElite && spawn.Room < 0 && spawn.Tag.Length == 0
                    && spawn.Drops.Length == 0 && spawn.Group.Length == 0 && spawn.Role == SpawnRole.None), Is.True, level.Id);

                int budget = (int)(tuning.Foes + tuning.FoesPerFloor * level.Floor);
                int foes = level.Spawns.Count(spawn => content.Enemies.Contains(spawn.Kind) && content.Enemies[spawn.Kind].CanBeElite
                    && spawn.Group.Length == 0);
                int expected = System.Math.Min(System.Math.Max(0, foes - budget), CountDroppable(content, level, tuning));
                Assert.That(gone.Count, Is.EqualTo(expected), level.Id);
                foreach (SoloKeepDef keep in tuning.Keep.Where(keep => level.Floor >= keep.FromFloor))
                {
                    int before = level.Spawns.Count(spawn => spawn.Kind == keep.Kind);
                    int left = floor.Npcs.Count(npc => npc.Kind == keep.Kind);
                    Assert.That(left, Is.GreaterThanOrEqualTo(System.Math.Min(before, keep.Count)));
                }
            }

            Assert.That(missing, Is.GreaterThan(5), "Einige Karten sind für einen allein zu voll.");
        }

        // Auf der Straße, ohne Aufgabe und Beute; je Art bleibt die Mindestzahl stehen.
        private static int CountDroppable(ContentDb content, LevelDef level, SoloStreetTuning tuning)
        {
            return level.Spawns.Where(spawn => content.Enemies.Contains(spawn.Kind) && content.Enemies[spawn.Kind].CanBeElite
                    && spawn.Room < 0 && spawn.Tag.Length == 0 && spawn.Drops.Length == 0 && spawn.Group.Length == 0
                    && spawn.Role == SpawnRole.None)
                .GroupBy(spawn => spawn.Kind).Sum(kind => System.Math.Min(kind.Count(),
                    level.Spawns.Count(spawn => spawn.Kind == kind.Key) - tuning.Keep.Where(keep => keep.Kind == kind.Key
                        && level.Floor >= keep.FromFloor).Select(keep => keep.Count).DefaultIfEmpty(0).Max()));
        }
    }
}
