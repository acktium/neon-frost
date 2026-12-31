using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Audio;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Audio
{
    /// <summary>Prüft, was in einer Lage zu hören ist: Ereignisse, Schleifen, Alarm, Ferne und Musik.</summary>
    public sealed class AudioDirectorTests
    {
        private const float Frame60 = 1f / 60f;
        private static readonly SimEvent[] Nothing = Array.Empty<SimEvent>();
        private static readonly string[] NoSounds = Array.Empty<string>();

        private readonly ContentDb _content = TestContent.Db;
        private AudioDirector _director;
        private AppSettings _settings;
        private AudioPlan _plan;
        private TestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _director = new AudioDirector(_content);
            _settings = new AppSettings(_content);
            _plan = new AudioPlan();
            _world = new TestWorld("##########", "#A.B.1..n#", "##########");
        }

        [Test]
        public void EveryEventKindSoundsWithoutError()
        {
            int sounded = 0;
            foreach (SimEventKind kind in Enum.GetValues(typeof(SimEventKind)))
            {
                Hear(new SimEvent(kind, _world.Big.Id, _world.Npc.Id, _world.Spot('1'), amount: 50f, key: KeyFor(kind)));
                sounded += _plan.Sounds.Count > 0 ? 1 : 0;
                Hear(null, 5f);
            }

            Assert.That(sounded, Is.GreaterThan(20));
        }

        [Test]
        public void EverySoundNamedInTheContentExists()
        {
            var named = new List<string>();
            named.AddRange(_content.Weapons.All.Select(weapon => weapon.Sound));
            named.AddRange(_content.Classes.All.Select(playable => playable.AbilitySound));
            named.AddRange(_content.Items.All.Select(item => item.Sound));
            named.AddRange(_content.Enemies.All.Select(enemy => enemy.DeathSound));
            named.AddRange(_content.Bosses.All.SelectMany(boss => new[] { boss.RoarSound, boss.DeathSound }));
            named.AddRange(_content.Tuning.Audio.FarSounds.SelectMany(set => set.Dark.Concat(set.Hope)).Select(far => far.Sound));
            Assert.That(named.Where(sound => !_content.Sounds.Contains(sound)), Is.Empty);
            Assert.That(named.Where(sound => _content.Sounds[sound].IsLoop), Is.Empty);
        }

        [Test]
        public void ShotOfAnEnemySoundsDifferent()
        {
            Hear(new SimEvent(SimEventKind.Shot, _world.Big.Id, pos: _world.Big.Pos, key: TestContent.Gun));
            Assert.That(_plan.Sounds.Single().Sound, Is.EqualTo(_content.Weapons[TestContent.Gun].Sound));
            Hear(new SimEvent(SimEventKind.Shot, _world.Npc.Id, pos: _world.Npc.Pos, key: TestContent.Gun));
            Assert.That(_plan.Sounds.Single().Sound, Is.EqualTo("enemy_shot"));
        }

        [Test]
        public void ManyPelletsMakeOneImpact()
        {
            var impacts = Enumerable.Range(0, 12)
                .Select(i => new SimEvent(SimEventKind.Impact, pos: _world.Big.Pos + new Vec2(i * 100f, 0f), key: "wall")).ToArray();
            Fill(impacts, Frame60);
            Assert.That(_plan.Sounds.Count, Is.EqualTo(1));
        }

        [Test]
        public void VoiceBudgetHoldsForAWholeBarrage()
        {
            var shots = Enumerable.Range(0, 200)
                .Select(i => new SimEvent(SimEventKind.Shot, _world.Big.Id, pos: _world.Big.Pos + new Vec2(i * 4f - 400f, i % 5 * 60f),
                    key: TestContent.Gun)).ToArray();
            int voices = _content.Tuning.Audio.MaxVoices;
            Fill(shots, Frame60);
            Assert.That(_plan.Sounds.Count, Is.InRange(1, voices * 2));
            Assert.That(_plan.Sounds.All(sound => sound.Gain > 0f && sound.Gain <= 1f), Is.True);
        }

        [Test]
        public void AlarmSoundsOnceAtItsStartAndNotAgain()
        {
            _world.Floor.Alarm.Left = 100f;
            _world.Floor.Alarm.Pos = _world.Big.Pos;
            Hear(new SimEvent(SimEventKind.AlarmChanged, pos: _world.Big.Pos, amount: 14f));
            Assert.That(_plan.Sounds.Count(sound => sound.Sound == "alarm"), Is.EqualTo(1));
            Assert.That(CountOver(14f, "alarm"), Is.EqualTo(0));
        }

        [Test]
        public void RainIsQuieterIndoorsAndSilentWithoutRain()
        {
            _world.Floor.Weather.Rain = 1f;
            Fill(Nothing, Frame60);
            float inside = LoopGain("amb_rain");
            Assert.That(inside, Is.GreaterThan(0f));
            Assert.That(inside, Is.LessThan(_content.Sounds["amb_rain"].Volume * 0.5f), "die Testkarte liegt unter einem Dach");
            _world.Floor.Weather.Rain = 0f;
            Fill(Nothing, Frame60);
            Assert.That(LoopGain("amb_rain"), Is.EqualTo(0f));
        }

        [Test]
        public void TheRoofOfTheTowerMufflesRainAndSteps()
        {
            var map = new TestMap("##########", "#~A~B~1~n#", "##########") { Weather = TestMap.OpenSky };
            float[] rain = new float[2];
            float[] step = new float[2];
            for (int i = 0; i < 2; i++)
            {
                _world = new TestWorld(map);
                _director = new AudioDirector(_content);
                foreach (Player player in _world.Floor.Players)
                {
                    MotionService.Teleport(player, player.Pos + new Vec2(48f, 0f));
                }

                _world.Floor.Weather.Rain = 1f;
                Hear(new SimEvent(SimEventKind.Footstep, _world.Big.Id, pos: _world.Big.Pos, amount: 50f, key: "ice"));
                step[i] = _plan.Sounds.Single().Gain;
                rain[i] = LoopGain("amb_rain");
                map.Weather = "{ \"outdoor\": true, \"roofedTileRects\": [ [0, 0, 10, 10] ] }";
            }

            Assert.That(rain[1], Is.LessThan(rain[0] * 0.8f));
            Assert.That(step[1], Is.LessThan(step[0]));
        }

        [Test]
        public void FireIsHeardFromItsSideAndOnlyNearby()
        {
            _world.Floor.ZoneList.Add(new Zone(900, ZoneEffect.Fire) { Pos = _world.Small.Pos + new Vec2(100f, 0f), Radius = 40f });
            Fill(Nothing, Frame60);
            LoopTarget fire = _plan.Loops.Single(loop => loop.Sound == "amb_fire");
            Assert.That(fire.Gain, Is.GreaterThan(0f));
            Assert.That(fire.Pan, Is.GreaterThan(0f));
            _world.Floor.ZoneList[0].Pos = _world.Small.Pos + new Vec2(5000f, 0f);
            Fill(Nothing, Frame60);
            Assert.That(LoopGain("amb_fire"), Is.EqualTo(0f));
        }

        [Test]
        public void FarSoundsComeOnlyInCalmAndNeverTwiceInARow()
        {
            _world.Npc.Brain.Mood = NpcMood.Combat;
            _world.Npc.Brain.TargetId = _world.Big.Id;
            Assert.That(Collect(60f), Is.Empty);
            _world.Npc.Brain.Mood = NpcMood.Calm;
            List<string> heard = Collect(200f);
            Assert.That(heard.Count, Is.GreaterThan(5));
            for (int i = 1; i < heard.Count; i++)
            {
                Assert.That(heard[i], Is.Not.EqualTo(heard[i - 1]));
            }
        }

        [Test]
        public void MusicFollowsTheSituation()
        {
            MusicDef music = _content.Music;
            string district = music.TrackByFloor[_world.Floor.Number];
            Assert.That(MusicIn(AudioScene.Floor).Track, Is.EqualTo(district));
            float calm = _plan.Music.Gain;
            _world.Npc.Brain.Mood = NpcMood.Combat;
            _world.Npc.Brain.TargetId = _world.Big.Id;
            Hear(null, 5f);
            Assert.That(_plan.Music.Gain, Is.LessThan(calm), "im Kampf tritt die Musik zurück");
            Assert.That(_plan.Music.Gain, Is.GreaterThan(0f));
            _world.Npc.Brain.Mood = NpcMood.Calm;
            Hear(null, 20f);
            Assert.That(_plan.Music.Gain, Is.EqualTo(calm).Within(0.001f));
            Assert.That(MusicIn(AudioScene.Campfire).Track, Is.EqualTo(music.States["campfire"].TargetId));
            Assert.That(MusicIn(AudioScene.GameOver).Track, Is.EqualTo(music.States["gameover"].TargetId));
            Assert.That(MusicIn(AudioScene.Menu).Track, Is.EqualTo(music.States["menu"].TargetId));
        }

        [Test]
        public void SilentRequestsLeaveNoTrace()
        {
            var far = new SimEvent(SimEventKind.Shot, _world.Npc.Id, pos: _world.Big.Pos + new Vec2(90000f, 0f), key: TestContent.Gun);
            Hear(far);
            Assert.That(_plan.Sounds, Is.Empty);
        }

        private string KeyFor(SimEventKind kind)
        {
            switch (kind)
            {
                case SimEventKind.Shot:
                case SimEventKind.Swing:
                case SimEventKind.Beam: return TestContent.Gun;
                case SimEventKind.AbilityUsed: return TestContent.Class;
                case SimEventKind.ItemUsed: return _content.Items.All[0].Id;
                case SimEventKind.Sound: return "explosion";
                case SimEventKind.StatusStarted: return "frozen";
                case SimEventKind.ObjectiveChanged: return "done";
                case SimEventKind.Death: return _world.Npc.Kind;
                case SimEventKind.TileChanged: return "rubble";
                case SimEventKind.PropDestroyed: return "crate";
                case SimEventKind.PropUsed: return "xmas_tree";
                default: return "";
            }
        }

        [Test]
        public void TowerAndEndingsPlayTheUsualMusicUntilTheyHaveTheirOwn()
        {
            var director = new MusicDirector(_content);
            MusicDef music = _content.Music;
            foreach (EndingDef ending in _content.Tuning.Endings.All)
            {
                MusicWish wish = director.Choose(AudioScene.Victory, ending.Id, null, default, 1f, Frame60);
                string moment = "ending_" + ending.Id;
                string usual = music.States[music.StateByMoment[moment]].TargetId;
                Assert.That(wish.Track, Is.EqualTo(music.Tracks.Contains(moment) ? moment : usual), ending.Id);
                Assert.That(wish.Gain, Is.GreaterThan(0f), ending.Id);
            }

            Assert.That(director.Choose(AudioScene.Summit, "", null, default, 1f, Frame60).Track, Is.Not.Empty);
        }

        private MusicWish MusicIn(AudioScene scene)
        {
            Fill(Nothing, Frame60, scene);
            return _plan.Music;
        }

        private float LoopGain(string loop)
        {
            return _plan.Loops.Where(target => target.Sound == loop).Sum(target => target.Gain);
        }

        private int CountOver(float seconds, string sound)
        {
            return Collect(seconds).Count(heard => heard == sound);
        }

        private List<string> Collect(float seconds)
        {
            var heard = new List<string>();
            for (float left = seconds; left > 0f; left -= 0.05f)
            {
                Fill(Nothing, 0.05f);
                heard.AddRange(_plan.Sounds.Select(sound => sound.Sound));
            }

            return heard;
        }

        private void Hear(SimEvent? simEvent, float deltaSeconds = Frame60)
        {
            Fill(simEvent.HasValue ? new[] { simEvent.Value } : Nothing, deltaSeconds);
        }

        private void Fill(IReadOnlyList<SimEvent> events, float deltaSeconds, AudioScene scene = AudioScene.Floor)
        {
            _plan.Clear();
            _director.Fill(_plan, new AudioInput
            {
                Events = events, Floor = _world.Floor, Scene = scene, UiSounds = NoSounds, DeltaSeconds = deltaSeconds
            }, _settings);
        }
    }
}
