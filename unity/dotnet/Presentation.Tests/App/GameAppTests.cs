using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.App
{
    /// <summary>Prüft den einen Einstieg für Unity: Schritte je Bild, Druckkanten, Bildplan, Pause, Einstellungen.</summary>
    public sealed class GameAppTests
    {
        private const float Frame60 = 1f / 60f;
        private RawInput _raw;
        private GameApp _app;

        [SetUp]
        public void SetUp()
        {
            _raw = new RawInput { MouseLogical = new Vec2(900f, 360f) };
            _app = Create(new MemorySaveStore());
        }

        [Test]
        public void AfterSixtyFramesThePlanShowsBothBrothersAndAnEnemy()
        {
            Player big = _app.Session.Floor.PlayerOf(BrotherId.Big);
            Npc npc = _app.Session.Floor.Npcs[0];
            npc.Pos = big.Pos + new Vec2(60f, 0f);
            npc.PrevPos = npc.Pos;
            Run(60);
            Assert.That(_app.Session.Floor.Tick, Is.EqualTo(60));
            ViewPlan view = _app.Frame.View(0);
            Assert.That(Shown(view, big.Class.Characters.Big), Is.EqualTo(1));
            Assert.That(Shown(view, _app.Session.Floor.PlayerOf(BrotherId.Small).Class.Characters.Small), Is.EqualTo(1));
            Assert.That(Shown(view, npc.Character), Is.GreaterThanOrEqualTo(1));
            Assert.That(view.Sprites.Count(sprite => sprite.Layer == SpriteLayer.Floor), Is.GreaterThan(100));
            Assert.That(view.Sprites.All(sprite => sprite.Sprite.Exists && sprite.Size.X > 0f), Is.True);
        }

        [TestCase(0.004f, 60, 14)]
        [TestCase(Frame60, 60, 60)]
        [TestCase(1f / 30f, 30, 60)]
        [TestCase(1f, 3, 12)]
        public void StepsFollowRealTimeButNeverMoreThanFourPerFrame(float delta, int frames, int expected)
        {
            for (int i = 0; i < frames; i++)
            {
                _app.Update(_raw, delta);
            }

            Assert.That(_app.Session.Floor.Tick, Is.EqualTo(expected).Within(1));
        }

        [Test]
        public void ButtonPressedInAFrameWithoutStepStillRollsExactlyOnce()
        {
            Run(5);
            Player big = _app.Session.Floor.PlayerOf(BrotherId.Big);
            _app.Update(_raw, 0.0001f);
            Press(_app.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.Dodge));
            _app.Update(_raw, 0.0001f);
            _raw.Keys = default;
            _raw.Mouse = MouseButtons.None;
            Assert.That(big.Mode, Is.EqualTo(PlayerMode.Free));
            _app.Update(_raw, Frame60);
            Assert.That(big.Mode, Is.EqualTo(PlayerMode.Rolling));
        }

        [Test]
        public void LostFocusPausesAndPlayingOnContinues()
        {
            Run(5);
            _raw.Focused = false;
            Run(5);
            _raw.Focused = true;
            Run(5);
            Assert.That(_app.Session.Floor.Tick, Is.EqualTo(5));
            Press(_app.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.Pause));
            Run(1);
            _raw.Keys = default;
            Run(5);
            Assert.That(_app.Session.Floor.Tick, Is.GreaterThan(5));
        }

        [Test]
        public void RunIsSavedAtTheStartOfTheFloor()
        {
            var saves = new MemorySaveStore();
            _app = Create(saves);
            Assert.That(saves.TryLoad(SaveNames.Run, out string text), Is.True);
            Assert.That(SaveGame.TryRead(TestContent.Db, text, out SaveGame _, out _), Is.True);
        }

        [Test]
        public void SettingsSurviveARestartAndReachTheRules()
        {
            var saves = new MemorySaveStore();
            _app = Create(saves);
            _app.Settings.Set("screen", "never");
            _app.Settings.Set("aim_assist", "off");
            Run(1);
            Assert.That(_app.Session.Run.Options.KeepTogether, Is.True);
            Assert.That(_app.Session.Run.Options.AimAssistFactor, Is.EqualTo(0f));
            saves.TrySave(SaveNames.Settings, _app.Settings.Write());
            Assert.That(Create(saves).Settings.Choice("screen"), Is.EqualTo("never"));
        }

        [Test]
        public void DamagedSettingsAreNamedAndSkipped()
        {
            var settings = new AppSettings(TestContent.Db);
            var problems = new List<string>();
            settings.Read("option.screen=quer\noption.gibt_es_nicht=1\noption.seat=small\nunsinn", problems);
            Assert.That(problems.Count, Is.EqualTo(2));
            Assert.That(settings.Choice("screen"), Is.EqualTo("dyn"));
            Assert.That(settings.Choice("seat"), Is.EqualTo("small"));
        }

        [Test]
        public void BrothersFarApartGetTheirOwnHalves()
        {
            _app.Settings.Set("screen", "split");
            Run(120);
            Assert.That(_app.Frame.ViewCount, Is.EqualTo(2));
            Assert.That(_app.Frame.View(0).Sprites, Is.Not.Empty);
            Assert.That(_app.Frame.View(1).Sprites, Is.Not.Empty);
        }

        [Test]
        public void ShotIsHeardInTheFrameItHappens()
        {
            Press(_app.Settings.Bindings.Primary(DeviceKind.KeyboardMouse, GameAction.Fire));
            int heard = 0;
            for (int i = 0; i < 10; i++)
            {
                _app.Update(_raw, Frame60);
                heard += _app.Audio.Sounds.Count;
            }

            Assert.That(heard, Is.GreaterThan(0));
            Assert.That(_app.Audio.Music.Track, Is.Not.Empty);
        }

        [Test]
        public void ViewPlanForgetsTheWeatherOfTheLastFrame()
        {
            var view = new ViewPlan { Weather = new WeatherLook { Kind = WeatherKind.Rain, Strength = 1f, Wind = Vec2.Right } };
            view.Clear();
            Assert.That(view.Weather.Kind, Is.EqualTo(WeatherKind.None));
            Assert.That(view.Weather.Strength, Is.EqualTo(0f));
        }

        [Test]
        public void WeatherOfTheFloorReachesTheView()
        {
            WeatherState weather = _app.Session.Floor.Weather;
            Run(1);

            // Das Wetter führt der Kern; verglichen wird, was er in diesem Bild wirklich hat.
            Assert.That(weather.Snow, Is.GreaterThan(0f));
            WeatherLook look = _app.Frame.View(0).Weather;
            Assert.That(look.Kind, Is.EqualTo(WeatherKind.Snow));
            Assert.That(look.Strength, Is.EqualTo(weather.Snow));
            Assert.That(look.Wind, Is.EqualTo(new Vec2(weather.Wind, 0f)));
        }

        [TestCaseSource(nameof(EveryDistrict))]
        public void EveryDistrictHasAllItsPictures(string level)
        {
            GameSession session = GameSession.StartRun(TestContent.Real,
                new RunSetup(1, "runner", "ghost", startFloor: TestContent.Real.Levels[level].Floor, level: level));
            var catalog = new SpriteCatalog();
            foreach (var sprite in TestContent.Real.Sprites.Sprites)
            {
                catalog.Add(sprite.Id);
            }

            var plan = new FramePlan();
            plan.View(0).Zoom = 0.1f;
            plan.View(0).Center = session.Floor.Map.Bounds.Center;
            new PlanBuilder(TestContent.Real, catalog).Build(plan, session.Floor, 1f);
            Assert.That(plan.View(0).Sprites.All(sprite => sprite.Sprite.Exists), Is.True);
            Assert.That(plan.View(0).Sprites.Count, Is.GreaterThan(session.Floor.Map.Width * session.Floor.Map.Height));
        }

        private static IEnumerable<string> EveryDistrict => TestContent.Real.Levels.All
            .GroupBy(level => level.DistrictNumber).Select(group => group.First().Id);

        private static GameApp Create(ISaveStore saves)
        {
            return new GameApp(TestContent.Db, saves, null,
                new StartOptions { Seed = 5, BigClass = TestContent.Class, SmallClass = TestContent.Class, SkipsMenus = true });
        }

        private static int Shown(ViewPlan view, string character)
        {
            return view.Sprites.Count(sprite => sprite.Sprite.Key.StartsWith("chars/" + character + "/"));
        }

        private void Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _app.Update(_raw, Frame60);
            }
        }

        private void Press(InputSource source)
        {
            if (source.Kind == SourceKind.Key)
            {
                _raw.Keys.Set(source.Key, true);
            }
            else
            {
                _raw.Mouse |= source.MouseButton;
            }
        }
    }
}
