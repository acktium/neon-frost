using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Audio;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Audio
{
    /// <summary>Prüft, welcher Schritt auf welchem Boden klingt und wie laut, dazu die Ruhe der Sprechblasen.</summary>
    public sealed class StepSoundTests
    {
        private const string Roof = "{ \"outdoor\": true, \"roofedTileRects\": [ [0, 0, 10, 10] ] }";
        private static readonly AudioTuning Tuning = TestContent.Db.Tuning.Audio;

        [TestCase("snow", Season.Winter, 0f, "step_snow")]
        [TestCase("snow", Season.Winter, 1f, "step_snow")]
        [TestCase("snow", Season.Summer, 0f, "step_asphalt")]
        [TestCase("snow", Season.Autumn, 1f, "step_wet")]
        [TestCase("street", Season.Winter, 0f, "step_asphalt")]
        [TestCase("sidewalk", Season.Winter, 0.1f, "step_asphalt")]
        [TestCase("sidewalk", Season.Spring, 0.4f, "step_wet")]
        [TestCase("ice", Season.Winter, 0f, "step_metal")]
        [TestCase("ice", Season.Summer, 0f, "step_wet")]
        [TestCase("floor_home", Season.Winter, 1f, "step_wood")]
        [TestCase("floor_bar", Season.Summer, 0f, "step_wood")]
        [TestCase("floor_factory", Season.Winter, 0f, "step_metal")]
        [TestCase("floor_office", Season.Winter, 1f, "step_indoor")]
        [TestCase("rubble", Season.Winter, 1f, "step_indoor")]
        public void TheGroundDecidesHowAStepSounds(string tile, Season season, float rain, string sound)
        {
            Assert.That(Step(tile, season, rain, TestMap.OpenSky).Sound, Is.EqualTo(sound));
        }

        [TestCase("snow")]
        [TestCase("ice")]
        [TestCase("street")]
        public void UnderTheRoofOfTheTowerNothingIsSnowyOrWet(string tile)
        {
            Assert.That(Step(tile, Season.Winter, 1f, Roof).Sound, Is.EqualTo("step_indoor"));
        }

        [Test]
        public void InsideIsQuieterAndSneakingQuieterStill()
        {
            float outside = Step("street", Season.Winter, 0f, TestMap.OpenSky).Gain;
            float inside = Step("floor_office", Season.Winter, 0f, TestMap.OpenSky).Gain;
            float sneaking = Step("floor_office", Season.Winter, 0f, TestMap.OpenSky, isSneaking: true).Gain;
            Assert.That(outside, Is.EqualTo(AudioRig.AtEar("step_asphalt", 1f)).Within(0.001f));
            Assert.That(inside, Is.LessThan(outside));
            Assert.That(sneaking, Is.EqualTo(inside * Tuning.Steps.SneakFactor).Within(0.001f));
            Assert.That(sneaking, Is.GreaterThan(Tuning.MinAudibleGain));
        }

        [Test]
        public void EveryGroundIsARealTile()
        {
            foreach (string tile in Tuning.Steps.Grounds.SelectMany(ground => ground.Tiles))
            {
                Assert.That(TestContent.Db.Tuning.Tiles.Kinds.Contains(tile), Is.True, tile);
            }
        }

        [Test]
        public void ManyVoicesAtOnceMurmurOnlyOnce()
        {
            var rig = new AudioRig("##################", "#A..............n#", "##################");
            rig.World.Npc.Pos = rig.World.Big.Pos + new Vec2(150f, 0f);
            var near = new SimEvent(SimEventKind.Bark, rig.World.Big.Id, pos: rig.World.Big.Pos);
            var beside = new SimEvent(SimEventKind.Bark, rig.World.Npc.Id, pos: rig.World.Npc.Pos);
            rig.Hear(near, beside);
            Assert.That(rig.Count("speech_blip"), Is.EqualTo(1));
            rig.Wait(TestContent.Db.Sounds["speech_blip"].MinGapSeconds + 0.05f);
            rig.Hear(beside);
            Assert.That(rig.Count("speech_blip"), Is.EqualTo(2));
        }

        private static SoundPlay Step(string tile, Season season, float rain, string weather, bool isSneaking = false)
        {
            var world = new TestWorld(new TestMap("######", "#A...#", "######") { Weather = weather });
            Player big = world.Big;
            TileMap map = world.Floor.Map;
            map.Replace(map.ToTile(big.Pos.X), map.ToTile(big.Pos.Y), TestContent.Db.Tuning.Tiles.Kinds[tile]);
            world.Floor.Season = season;
            world.Floor.Weather.Rain = rain;
            big.Motion.IsSneaking = isSneaking;
            var rig = new AudioRig(world);
            rig.Hear(new SimEvent(SimEventKind.Footstep, big.Id, pos: big.Pos, amount: 50f, key: tile));
            return rig.Heard.Single();
        }
    }
}
