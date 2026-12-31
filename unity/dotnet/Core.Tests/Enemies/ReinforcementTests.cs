using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft, welcher Lärm Verstärkung ruft, wohin sie geht und dass sie nie vor den Augen der Brüder erscheint.</summary>
    public sealed class ReinforcementTests
    {
        [Test]
        public void OnlyShotsAndExplosionsInTheRestrictedAreaCount()
        {
            Assert.That(NoiseAfter(true, NoiseCause.Explosion), Is.GreaterThan(1f));
            Assert.That(NoiseAfter(true, NoiseCause.Shot), Is.InRange(0.01f, 1f));
            Assert.That(NoiseAfter(true, NoiseCause.Other), Is.EqualTo(0f), "Rammen und Schläge rufen niemanden.");
            Assert.That(NoiseAfter(false, NoiseCause.Explosion), Is.EqualTo(0f), "Draußen ruft Lärm keine Verstärkung.");
        }

        [Test]
        public void ItSearchesWhereTheNoiseWasAndIsAngry()
        {
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++)
            {
                rows[y] = y == 0 || y == rows.Length - 1 ? new string('#', 30)
                    : "#............" + (y == 11 ? "L" : "#") + new string('.', 15) + "#";
            }

            rows[2] = "#.A" + rows[2].Substring(3);
            var world = new TestWorld(new TestMap(rows) { RestrictedTiles = "1, 1, 28, 12" }, floor: 6);
            FloorContext c = world.Context;
            world.Step();
            Vec2 heard = world.Big.Pos;
            for (int i = 0; i < 10; i++)
            {
                NoiseService.Make(c, heard, 700f, world.Big.Id, cause: NoiseCause.Explosion);
                world.Step();
            }

            Assert.That(Vec2.Distance(world.Floor.Alarm.ReinforcementPos, heard), Is.LessThan(1f));
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.Spawned) > 0, 14f), Is.True,
                "Die Wache hat eine Schlüsselkarte und kommt durch die verriegelte Tür.");
            world.Step();
            Assert.That(world.Floor.Npcs.All(npc => npc.Brain.IsAlerted && npc.Brain.IsProvoked), Is.True);
        }

        [Test]
        public void WithoutAHiddenEntranceNobodyComes()
        {
            var world = new TestWorld(new TestMap("############", "#.A........#", "#..........#", "############")
            {
                RestrictedTiles = "1, 1, 10, 2"
            }, floor: 6);
            FloorContext c = world.Context;
            for (int i = 0; i < 5; i++)
            {
                NoiseService.Make(c, world.Big.Pos, 700f, world.Big.Id, cause: NoiseCause.Explosion);
                world.Step();
            }

            Assert.That(world.CountEvents(SimEventKind.Reinforcement), Is.EqualTo(1));
            for (int i = 0; i < 40 && !world.Events.Any(happened => happened.Key == "notices.reinforcement_blocked"); i++)
            {
                AlarmService.Raise(c, world.Big.Pos, 0, AlarmReasons.Noise);
                world.Step(Sim.TickRate);
            }

            Assert.That(world.Events.Any(happened => happened.Key == "notices.reinforcement_blocked"), Is.True);
            Assert.That(world.CountEvents(SimEventKind.Spawned), Is.EqualTo(0));
        }

        private static float NoiseAfter(bool isRestricted, NoiseCause cause)
        {
            var arena = new EnemyArena(4, isRestricted: isRestricted);
            NoiseService.Make(arena.World.Context, arena.Big.Pos, 700f, arena.Big.Id, cause: cause);
            arena.World.Step();
            return arena.Floor.Alarm.Noise;
        }
    }
}
