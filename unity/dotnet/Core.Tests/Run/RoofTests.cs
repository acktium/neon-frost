using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die eine Frage nach drinnen und draußen: Unter dem Dach des Turms gilt kein Wetter, davor schon.</summary>
    public sealed class RoofTests
    {
        // Links zehn Spalten Dach, rechts Freiland.
        private static TestWorld HalfRoofed(string row)
        {
            string wall = new string('#', row.Length);
            return new TestWorld(new TestMap(wall, row, wall)
            {
                Weather = "{ \"outdoor\": true, \"roofedTileRects\": [ [0, 0, 10, 10] ] }"
            });
        }

        [Test]
        public void TheLobbyOfFloorNineIsInsideAndItsForecourtIsNot()
        {
            FloorState floor = GameSession.StartRun(TestContent.Real,
                new RunSetup(3, "tank", "runner", startFloor: 9, level: "e09_v01")).Floor;
            Assert.That(floor.IsInside(floor.Players[0].Pos), Is.False, "Vorplatz");
            Assert.That(floor.IsInside(floor.Elevator.Pos), Is.True, "Lobby");
            FloorState tower = GameSession.StartRun(TestContent.Real,
                new RunSetup(3, "tank", "runner", startFloor: 10, level: "e10_v01")).Floor;
            Assert.That(tower.IsInside(tower.Players[0].Pos), Is.True, "Ebene 10");
        }

        [Test]
        public void StormSlowsNobodyAndDrownsNoNoiseUnderTheRoof()
        {
            TestWorld world = HalfRoofed("#A...............B...#");
            WeatherState weather = world.Floor.Weather;
            weather.Snow = 1f;
            weather.Storm = 1f;
            FloorContext c = world.Context;
            Assert.That(PlayerStats.SpeedOf(c, world.Big), Is.EqualTo(world.Big.Class.SpeedPxPerSecond).Within(0.01f));
            Assert.That(PlayerStats.SpeedOf(c, world.Small),
                Is.EqualTo(world.Small.Class.SpeedPxPerSecond * (1f - c.Tuning.Weather.SnowSlowdown)).Within(0.01f));
            Assert.That(WeatherSystem.NoiseFactor(c.Tuning.Weather, world.Floor, world.Big.Pos), Is.EqualTo(1f));
            Assert.That(WeatherSystem.NoiseFactor(c.Tuning.Weather, world.Floor, world.Small.Pos), Is.LessThan(1f));
        }

        [TestCase("#s.....A.............#", true)]
        [TestCase("#...........s.....A..#", false)]
        public void StormShortensOnlyTheSightOfGuardsOutside(string row, bool canSee)
        {
            TestWorld world = HalfRoofed(row);
            Npc guard = world.Npc;
            guard.Facing = Vec2.Right;

            // Ohne Sturm reicht die Sicht knapp bis zu Kai.
            guard.SightPx = Vec2.Distance(guard.Pos, world.Big.Pos) + 10f;
            Assert.That(PerceptionSight.CanSee(world.Context, guard, world.Big), Is.True);
            world.Floor.Weather.Storm = 1f;
            Assert.That(PerceptionSight.CanSee(world.Context, guard, world.Big), Is.EqualTo(canSee));
        }

        [Test]
        public void WeatherFadesOnceEveryoneIsUnderTheRoofAndItsClockWaits()
        {
            TestWorld world = HalfRoofed("#A...............B...#");
            WeatherState weather = world.Floor.Weather;
            world.Step(60);
            Assert.That(weather.Snow, Is.GreaterThan(0.5f), "Milo steht noch draußen.");
            MotionService.Teleport(world.Small, world.Big.Pos + new Vec2(60f, 0f));
            world.Step((int)(world.Context.Tuning.Weather.RoofBlendSeconds * Sim.TickRate) + 2);
            Assert.That(weather.Snow, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(weather.LightFactor, Is.EqualTo(1f).Within(1e-4f));
            float left = weather.Left;
            world.Step(60);
            Assert.That(weather.Left, Is.EqualTo(left));
            MotionService.Teleport(world.Small, world.Spot('B'));
            world.Step(120);
            Assert.That(weather.Snow, Is.GreaterThan(0.5f));
        }

        [TestCase(false, 70f, 260f)]
        [TestCase(true, 150f, 300f)]
        public void LightningKeepsItsDistanceAndMoreInAFight(bool isFight, float min, float max)
        {
            string wall = new string('#', 40);
            string open = "#" + new string('.', 38) + "#";
            var rows = new string[24];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = i == 0 || i == rows.Length - 1 ? wall : open;
            }

            rows[12] = "#" + new string('.', 18) + "A.....s" + new string('.', 13) + "#";
            var world = new TestWorld(new TestMap(rows) { Weather = TestMap.OpenSky });
            FloorContext c = world.Context;
            WeatherState weather = world.Floor.Weather;
            WeatherSystem.Step(c);
            WeatherSystem.ChangeTo(c, weather, "sturm");
            weather.Blend = 1f;
            weather.Left = 1000f;
            if (isFight)
            {
                world.MakeFight(world.Npc, world.Big);
            }

            world.Big.Velocity = new Vec2(100f, 0f);
            Vec2 ahead = world.Big.Pos + world.Big.Velocity * c.Tuning.Weather.LightningLeadSeconds;
            float nearest = float.MaxValue;
            float farthest = 0f;
            for (int i = 0; i < 200; i++)
            {
                weather.LightningGapLeft = 0f;
                weather.LightningLeft = 0f;
                WeatherSystem.Step(c);
                Assert.That(weather.LightningLeft, Is.GreaterThan(0f));
                float distance = Vec2.Distance(weather.LightningPos, ahead);
                nearest = System.MathF.Min(nearest, distance);
                farthest = System.MathF.Max(farthest, distance);
            }

            Assert.That(nearest, Is.InRange(min - 0.1f, min + 25f));
            Assert.That(farthest, Is.InRange(max - 25f, max + 0.1f));
        }
    }
}
