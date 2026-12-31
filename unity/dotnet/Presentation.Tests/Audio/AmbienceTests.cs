using System;
using System.Linq;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Audio;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Audio
{
    /// <summary>Prüft Kampfstimmung, Musikblende, Fernklänge, Hoffnungsmoment und die Mischung der Schleifen.</summary>
    public sealed class AmbienceTests
    {
        private static readonly AudioTuning Tuning = TestContent.Db.Tuning.Audio;
        private static readonly MusicDef Music = TestContent.Db.Music;
        private AudioRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new AudioRig("##########", "#A.B....n#", "##########");
        }

        [Test]
        public void FightAmongStrangersDoesNotChangeTheMood()
        {
            _rig.World.Npc.Brain.Mood = NpcMood.Combat;
            _rig.World.Npc.Brain.TargetId = 987654;
            Assert.That(CombatMood.Of(_rig.World.Floor).IsCombat, Is.False);
            _rig.World.Npc.Brain.TargetId = _rig.World.Small.Id;
            Assert.That(CombatMood.Of(_rig.World.Floor).IsCombat, Is.True);
        }

        [Test]
        public void MusicReturnsSlowlyAndOnlyAfterTheFightHasDiedDown()
        {
            _rig.Fill();
            float full = _rig.Plan.Music.Gain;
            Fight(true);
            _rig.Wait(3f, AudioRig.Frame);
            Fight(false);
            _rig.Fill();
            float during = _rig.Plan.Music.Gain;
            Assert.That(during, Is.LessThan(full * 0.9f));
            _rig.Wait(Tuning.Events.CombatLingerSeconds - 0.1f, AudioRig.Frame);
            float lingering = _rig.Plan.Music.Gain;
            Assert.That(lingering, Is.LessThan(full * 0.91f), "noch vier Sekunden Kampfstimmung");
            _rig.Wait(0.1f + Music.Duck.ReleaseSeconds, AudioRig.Frame);
            float share = (_rig.Plan.Music.Gain - lingering) / (full - lingering);
            Assert.That(share, Is.EqualTo(1f - MathF.Exp(-1f)).Within(0.04f));
        }

        [Test]
        public void ReturningTrackCancelsTheFadeQuickly()
        {
            _rig.Wait(5f);
            string district = _rig.Plan.Music.Track;
            _rig.Fill(0.1f, AudioScene.GameOver);
            Assert.That(_rig.Plan.Music.FadeInSeconds, Is.EqualTo(Music.States["gameover"].FadeInSeconds));
            _rig.Fill(0.1f);
            Assert.That(_rig.Plan.Music.Track, Is.EqualTo(district));
            Assert.That(_rig.Plan.Music.FadeInSeconds, Is.EqualTo(Music.CancelFadeSeconds));
            Assert.That(_rig.Plan.Music.FadeOutSeconds, Is.EqualTo(Music.CancelFadeSeconds));
            _rig.Wait(5f);
            _rig.Fill(0.1f, AudioScene.GameOver);
            _rig.Fill(3f, AudioScene.GameOver);
            _rig.Fill(0.1f);
            Assert.That(_rig.Plan.Music.FadeInSeconds, Is.EqualTo(Music.States["explore"].FadeInSeconds), "war schon verklungen");
        }

        [Test]
        public void TrackVolumeIsBaseTimesGain()
        {
            foreach (MusicTrackDef track in Music.Tracks.All)
            {
                Assert.That(track.Volume, Is.EqualTo(Music.BaseVolume * track.Gain).Within(0.0001f));
            }
        }

        [Test]
        public void FarSoundsVaryInSideAndLevelAndAreDullUnderARoof()
        {
            Assert.That(_rig.World.Floor.Map.At(_rig.World.Big.Pos).IsOutdoor, Is.False);
            _rig.Wait(900f);
            Assert.That(_rig.Heard.Count, Is.GreaterThan(20));
            float width = Tuning.Ambience.FarPan * (1f - Tuning.Ambience.FarPanInsideLoss);
            Assert.That(_rig.Heard.Min(play => play.Pan), Is.InRange(-width, -0.1f));
            Assert.That(_rig.Heard.Max(play => play.Pan), Is.InRange(0.1f, width));
            Assert.That(_rig.Heard.All(play => MathF.Abs(play.Muffle - Tuning.Ambience.FarInsideMuffle) < 0.001f), Is.True);
            foreach (var same in _rig.Heard.GroupBy(play => play.Sound).Where(group => group.Count() > 4))
            {
                Assert.That(same.Max(play => play.Gain), Is.GreaterThan(same.Min(play => play.Gain) * 1.05f), same.Key);
                float table = Tuning.FarSounds.First(set => set.District == _rig.World.Floor.Def.District).Dark
                    .Single(def => def.Sound == same.Key).Gain;
                float loudest = table * (1f - Tuning.Ambience.FarInsideLoss) * Tuning.EffectFactor;
                Assert.That(same.Max(play => play.Gain), Is.LessThanOrEqualTo(loudest + 0.001f), same.Key);
            }
        }

        [Test]
        public void DistanceStaysSilentForAWhileAfterAFight()
        {
            int heard = 0;
            for (int i = 0; i < 20; i++)
            {
                // Verschieden lange Ruhe dazwischen: Die Uhr steht bei jedem Kampf woanders.
                _rig.Wait(i * 0.7f);
                heard += _rig.Heard.Count;
                Fight(true);
                _rig.Fill();
                Fight(false);
                _rig.Heard.Clear();
                _rig.Wait(Tuning.Events.CombatLingerSeconds + Tuning.Ambience.FarAfterFightSeconds - 0.2f);
                Assert.That(_rig.Heard, Is.Empty);
            }

            Assert.That(heard, Is.GreaterThan(3));
        }

        [Test]
        public void PowerBringsCheerThenBellOncePerFloor()
        {
            _rig.Fill();
            string bed = _rig.Plan.Loops.Single(loop => TestContent.Db.Sounds[loop.Sound].Group == "bed").Sound;
            float before = _rig.Loop(bed).Gain;
            _rig.World.Floor.Elevator.IsOpen = true;
            _rig.Wait(0.4f);
            Assert.That(_rig.Heard, Is.Empty);
            _rig.Wait(1.5f);
            Assert.That(_rig.Heard.Select(play => play.Sound), Is.EqualTo(new[] { "crowd_cheer" }));
            Assert.That(_rig.Heard[0].Gain, Is.EqualTo(0.6f * Tuning.EffectFactor).Within(0.001f));
            _rig.Wait(1f);
            Assert.That(_rig.Heard.Select(play => play.Sound), Is.EqualTo(new[] { "crowd_cheer", "church_bell" }));
            Assert.That(_rig.Loop(bed).Gain, Is.EqualTo(before * Tuning.Ambience.BedHopeFactor).Within(0.001f));
            _rig.Wait(10.5f);
            Assert.That(_rig.Heard.Count, Is.EqualTo(2), "vierzehn Sekunden lang nichts anderes");
        }

        [Test]
        public void CampfireIsAsLoudAsInTheTemplate()
        {
            _rig.Fill(AudioRig.Frame, AudioScene.Campfire);
            Assert.That(_rig.Loop("amb_fire").Gain, Is.EqualTo(0.48f).Within(0.001f));
        }

        [Test]
        public void WeatherPushesTheBedBackAndTheRoomForward()
        {
            _rig.Fill();
            string bed = _rig.Plan.Loops.Single(loop => TestContent.Db.Sounds[loop.Sound].Group == "bed").Sound;
            float bedBefore = _rig.Loop(bed).Gain;
            float roomBefore = _rig.Loop("amb_indoor").Gain;
            _rig.World.Floor.Weather.Rain = 1f;
            _rig.Fill();
            Assert.That(_rig.Loop(bed).Gain, Is.EqualTo(bedBefore * 0.62f).Within(0.002f));
            Assert.That(_rig.Loop("amb_indoor").Gain, Is.EqualTo(roomBefore * 1.25f).Within(0.002f));
        }

        [Test]
        public void FireCountsFromItsEdgeAndGlidesToTheOtherSide()
        {
            var fire = new Zone(900, ZoneEffect.Fire) { Pos = _rig.World.Small.Pos + new Vec2(100f, 0f), Radius = 10f };
            _rig.World.Floor.ZoneList.Add(fire);
            _rig.Fill();
            LoopTarget small = _rig.Loop("amb_fire");
            fire.Radius = 100f;
            _rig.Fill();
            Assert.That(_rig.Loop("amb_fire").Gain, Is.GreaterThan(small.Gain * 1.05f));
            _rig.World.Big.Pos = _rig.World.Small.Pos;
            fire.Pos = _rig.World.Small.Pos - new Vec2(100f, 0f);
            float before = _rig.Loop("amb_fire").Pan;
            _rig.Fill();
            Assert.That(_rig.Loop("amb_fire").Pan, Is.EqualTo(before - 3f * AudioRig.Frame).Within(0.001f));
            _rig.Wait(2f);
            Assert.That(_rig.Loop("amb_fire").Pan, Is.LessThan(-0.1f));
        }

        private void Fight(bool isOn)
        {
            _rig.World.Npc.Brain.Mood = isOn ? NpcMood.Combat : NpcMood.Calm;
            _rig.World.Npc.Brain.TargetId = isOn ? _rig.World.Big.Id : 0;
        }
    }
}
