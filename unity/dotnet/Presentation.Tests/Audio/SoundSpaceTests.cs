using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Audio;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Audio
{
    /// <summary>Prüft, wie ein Ort klingt: Hörer, Entfernung, Seite, Wände, Fenster, Pflichtklänge.</summary>
    public sealed class SoundSpaceTests
    {
        private readonly SoundSpace _space = new SoundSpace(TestContent.Db.Tuning.Audio);

        [Test]
        public void ListenerIsTheNearestStandingBrother()
        {
            var world = new TestWorld("##########", "#A..1...B#", "##########");
            Assert.That(SoundSpace.ListenerFor(world.Floor, world.Spot('1')), Is.SameAs(world.Big));
            world.Big.Mode = PlayerMode.Downed;
            Assert.That(SoundSpace.ListenerFor(world.Floor, world.Spot('1')), Is.SameAs(world.Small));
            world.Small.Mode = PlayerMode.Downed;
            Assert.That(SoundSpace.ListenerFor(world.Floor, world.Spot('1')), Is.SameAs(world.Big));
        }

        [Test]
        public void FartherIsQuieterAndSilentAtTheRadius()
        {
            float last = 2f;
            for (float distance = 0f; distance < 1000f; distance += 50f)
            {
                float gain = _space.Falloff(distance, 1000f);
                Assert.That(gain, Is.LessThan(last).And.GreaterThan(0f));
                last = gain;
            }

            Assert.That(_space.Falloff(0f, 1000f), Is.EqualTo(1f));
            Assert.That(_space.Falloff(1000f, 1000f), Is.EqualTo(0f));
        }

        [Test]
        public void SoundComesFromItsSide()
        {
            var world = new TestWorld("##########", "#1..A...2#", "##########");
            Assert.That(Hear(world, '1').Pan, Is.LessThan(-0.1f));
            Assert.That(Hear(world, '2').Pan, Is.GreaterThan(0.1f));
        }

        [Test]
        public void WallMakesQuieterAndDuller()
        {
            var open = new TestWorld("########", "#A...1.#", "########");
            var walled = new TestWorld("########", "#A.#.1.#", "########");
            var window = new TestWorld("########", "#A.W.1.#", "########");
            HeardSound free = Hear(open, '1');
            HeardSound behindWall = Hear(walled, '1');
            HeardSound behindWindow = Hear(window, '1');
            Assert.That(free.Muffle, Is.EqualTo(0f));
            Assert.That(behindWall.Gain, Is.LessThan(behindWindow.Gain));
            Assert.That(behindWindow.Gain, Is.LessThan(free.Gain));
            Assert.That(behindWall.Muffle, Is.GreaterThan(behindWindow.Muffle));
        }

        [TestCase("#A.#.1.#", 1)]
        [TestCase("#A.##.1#", 2)]
        [TestCase("#A#.#.1#", 2)]
        [TestCase("#A....1#", 0)]
        public void EveryWallTileCounts(string row, int expected)
        {
            var world = new TestWorld("########", row, "########");
            SoundSpace.CountObstacles(world.Floor.Map, world.Big.Pos, world.Spot('1'), out int walls, out _);
            Assert.That(walls, Is.EqualTo(expected));
        }

        [Test]
        public void MandatorySoundIsHeardFromAnywhere()
        {
            var world = new TestWorld("####", "#A.#", "####");
            SoundDef alarm = TestContent.Db.Sounds["alarm"];
            var request = new SoundRequest
            {
                Sound = alarm, Level = alarm.Volume, IsPlaced = true, IsMandatory = true,
                Pos = world.Big.Pos + new Vec2(alarm.RadiusPx * 3f, 0f)
            };
            HeardSound heard = _space.Hear(world.Floor, request);
            Assert.That(heard.Gain, Is.EqualTo(alarm.MinGain));
            Assert.That(heard.Pan, Is.GreaterThan(0f));
            request.IsMandatory = false;
            Assert.That(_space.Hear(world.Floor, request).Gain, Is.EqualTo(0f));
        }

        private HeardSound Hear(TestWorld world, char place)
        {
            SoundDef shot = TestContent.Db.Sounds["shoot_pistol"];
            return _space.Hear(world.Floor, new SoundRequest { Sound = shot, Level = 1f, IsPlaced = true, Pos = world.Spot(place) });
        }
    }
}
