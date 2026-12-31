using System;
using System.Linq;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Math;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Audio;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Audio
{
    /// <summary>Prüft Wiederholsperre, Höchstzahl der Stimmen und Vorrang.</summary>
    public sealed class VoicePoolTests
    {
        private static readonly int Voices = TestContent.Db.Tuning.Audio.MaxVoices;
        private VoicePool _pool;

        [SetUp]
        public void SetUp()
        {
            _pool = new VoicePool(TestContent.Db.Tuning.Audio);
        }

        [Test]
        public void SameSoundAtTheSamePlaceWaitsForItsGap()
        {
            SoundRequest shot = Request("shoot_pistol", 0);
            Assert.That(shot.Sound.MinGapSeconds, Is.GreaterThan(0f));
            Assert.That(_pool.TryStart(shot), Is.True);
            Assert.That(_pool.TryStart(shot), Is.False);
            Assert.That(_pool.TryStart(Request("shoot_pistol", 5)), Is.True, "anderer Ort");
            _pool.Advance(shot.Sound.MinGapSeconds + 0.001f);
            Assert.That(_pool.TryStart(shot), Is.True);
        }

        [Test]
        public void NeverMoreVoicesThanAllowedAndTheyBecomeFree()
        {
            Fill("shoot_pistol", Voices * 2);
            Assert.That(_pool.ActiveCount, Is.EqualTo(Voices));
            _pool.Advance(60f);
            Assert.That(_pool.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void ImportantSoundDisplacesAnUnimportantOneButNotTheOtherWayRound()
        {
            SoundDef[] placed = TestContent.Db.Sounds.All.Where(sound => !sound.IsLoop && !sound.IsMandatory)
                .OrderBy(sound => sound.Priority).ToArray();
            SoundDef low = placed.First();
            SoundDef high = placed.Last();
            Assert.That(high.Priority, Is.GreaterThan(low.Priority));
            Fill(low.Id, Voices);
            Assert.That(_pool.TryStart(Request(high.Id, 1000)), Is.True);
            SetUp();
            Fill(high.Id, Voices);
            Assert.That(_pool.TryStart(Request(low.Id, 1000)), Is.False);
        }

        [Test]
        public void ManyLoudSoundsDampNewOnesAndSilenceBringsThemBack()
        {
            SoundDef shot = TestContent.Db.Sounds["shoot_pistol"];
            SoundDef blast = TestContent.Db.Sounds["explosion"];
            Assert.That(blast.Priority, Is.GreaterThanOrEqualTo(8));
            Assert.That(_pool.DampingFor(shot), Is.EqualTo(1f));
            _pool.TryStart(Request("shoot_pistol", 0), 0.15f);
            Assert.That(_pool.DampingFor(shot), Is.EqualTo(1f), "Ein leiser Schuss drückt nichts.");
            for (int i = 1; i <= 3; i++)
            {
                _pool.TryStart(Request("shoot_pistol", i * 5), 0.6f);
            }

            // Last 3 * 0,36 + 0,0225 = 1,1025.
            float expected = 1f / MathF.Sqrt(1f + 1.2f * 1.1025f);
            Assert.That(_pool.DampingFor(shot), Is.EqualTo(expected).Within(0.001f));
            Assert.That(_pool.DampingFor(blast), Is.EqualTo(MathF.Sqrt(expected)).Within(0.001f));
            Fill("shoot_pistol", Voices);
            Assert.That(_pool.DampingFor(shot), Is.EqualTo(0.5f), "Leiser als halb wird nichts.");
            _pool.Advance(60f);
            Assert.That(_pool.DampingFor(shot), Is.EqualTo(1f));
        }

        [Test]
        public void MandatorySoundAlwaysStartsAndIsNeverDisplaced()
        {
            SoundRequest alarm = Request("alarm", 0);
            alarm.IsMandatory = true;
            Fill(TestContent.Db.Sounds.All.OrderBy(sound => sound.Priority).Last(sound => !sound.IsLoop).Id, Voices);
            Assert.That(_pool.TryStart(alarm), Is.True);
            SetUp();
            for (int i = 0; i < Voices; i++)
            {
                SoundRequest many = Request("alarm", i * 3);
                many.IsMandatory = true;
                Assert.That(_pool.TryStart(many), Is.True);
            }

            Assert.That(_pool.TryStart(Request("explosion_big", 500)), Is.False, "alle Stimmen tragen Pflichtklänge");
        }

        private void Fill(string sound, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _pool.TryStart(Request(sound, i * 3));
            }
        }

        private static SoundRequest Request(string sound, int cell)
        {
            return new SoundRequest
            {
                Sound = TestContent.Db.Sounds[sound], Level = 1f, IsPlaced = true,
                Pos = new Vec2(cell * TestContent.Db.Tuning.Audio.GridPx + 1f, 1f)
            };
        }
    }
}
