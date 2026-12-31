using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft Licht und Wetter an Zahlen: Wetterbild je Zustand, Umgebungslicht, Strom, Lampen, Nebel, Wolken.</summary>
    public sealed class LightAndWeatherTests
    {
        private static readonly SceneTuning Scene = TestContent.Real.Tuning.Scene;

        [TestCase("schnee", WeatherKind.Snow)]
        [TestCase("bewoelkt", WeatherKind.Snow)]
        [TestCase("sonne", WeatherKind.Snow)]
        [TestCase("klar", WeatherKind.Snow)]
        [TestCase("regen", WeatherKind.Rain)]
        [TestCase("sturm", WeatherKind.Rain)]
        [TestCase("blizzard", WeatherKind.Blizzard)]
        [TestCase("bluetenregen", WeatherKind.Fog)]
        [TestCase("fruehlingswolken", WeatherKind.Fog)]
        [TestCase("fruehlingsregen", WeatherKind.Rain)]
        [TestCase("schauer", WeatherKind.Rain)]
        [TestCase("fruehlingssonne", WeatherKind.Fog)]
        [TestCase("sommernacht", WeatherKind.Fog)]
        [TestCase("tropennacht", WeatherKind.Fog)]
        [TestCase("sommerwolken", WeatherKind.Fog)]
        [TestCase("platzregen", WeatherKind.Rain)]
        [TestCase("sommergewitter", WeatherKind.Rain)]
        [TestCase("sommersonne", WeatherKind.Fog)]
        [TestCase("laubwind", WeatherKind.Fog)]
        [TestCase("herbstwolken", WeatherKind.Fog)]
        [TestCase("herbstnebel", WeatherKind.Fog)]
        [TestCase("dauerregen", WeatherKind.Rain)]
        [TestCase("blattsturm", WeatherKind.Fog)]
        [TestCase("herbstsonne", WeatherKind.Fog)]
        public void EveryWeatherShowsItsOwnPrecipitation(string id, WeatherKind expected)
        {
            WeatherStateDef def = TestContent.Real.Tuning.Weather.States[id];
            WeatherLook look = WeatherPainter.LookOf(StateOf(def), Scene.Sky);
            Assert.That(look.Kind, Is.EqualTo(expected));
            float strength = expected == WeatherKind.Rain ? def.Rain : expected == WeatherKind.Fog ? def.Fog : def.Snow;
            Assert.That(look.Strength, Is.EqualTo(strength).Within(0.001f));
            Assert.That(look.Fog, Is.EqualTo(def.Fog).Within(0.001f));
            Assert.That(look.Clouds, Is.EqualTo(def.Clouds));
        }

        [Test]
        public void EveryWeatherStateIsCoveredAbove()
        {
            Assert.That(TestContent.Real.Tuning.Weather.States.All.Count, Is.EqualTo(24));
        }

        [Test]
        public void FogAloneIsShownAsFogAndAGustMakesItDenser()
        {
            var weather = new WeatherState { Fog = 0.3f };
            WeatherLook calm = WeatherPainter.LookOf(weather, Scene.Sky);
            weather.Gust = 1f;
            WeatherLook gust = WeatherPainter.LookOf(weather, Scene.Sky);
            Assert.That(calm.Kind, Is.EqualTo(WeatherKind.Fog));
            Assert.That(calm.Strength, Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(gust.Fog, Is.EqualTo(Scene.Sky.GustFog).Within(0.001f));
            weather.Fog = 0.9f;
            Assert.That(WeatherPainter.LookOf(weather, Scene.Sky).Fog, Is.EqualTo(0.9f).Within(0.001f), "Eine Böe lichtet keinen Nebel");
        }

        [Test]
        public void SnowAndRainOverlapAndStormSlantsAndSpeedsThem()
        {
            var weather = new WeatherState { Snow = 0.4f, Rain = 0.7f, Wind = 0.5f, Sun = 0.2f };
            WeatherLook calm = WeatherPainter.LookOf(weather, Scene.Sky);
            Assert.That(new[] { calm.Snow, calm.Rain, calm.Sun }, Is.EqualTo(new[] { 0.4f, 0.7f, 0.2f }));
            Assert.That(calm.Slant, Is.EqualTo(0.5f * 0.3f).Within(0.001f));
            weather.Storm = 1f;
            weather.Wind = -1f;
            Assert.That(WeatherPainter.LookOf(weather, Scene.Sky).Slant, Is.EqualTo(-1.3f).Within(0.001f), "begrenzt");
        }

        [Test]
        public void FlakesFallWithTimeAndNeverJumpBackwards()
        {
            var painter = new WeatherPainter(Scene.Sky, Scene.Seasons);
            FloorState floor = new TestWorld("#####", "#A.B#", "#####").Floor;
            Calm(floor.Weather);
            floor.Weather.Wind = 0.5f;
            var view = new ViewPlan();
            for (int i = 0; i < 60; i++)
            {
                painter.Update(floor, 1f / 60f);
            }

            painter.Paint(floor, view);
            Assert.That(view.Weather.FallPhase, Is.EqualTo(1f).Within(0.001f));
            Assert.That(view.Weather.DriftPhase, Is.EqualTo(0.5f).Within(0.001f));
            painter.Clear();
            painter.Paint(floor, view);
            Assert.That(view.Weather.FallPhase, Is.EqualTo(1f).Within(0.001f), "Auch über einen Ebenenwechsel ohne Sprung");
        }

        [Test]
        public void BrightAreasAreCaughtAndDarkOnesStay()
        {
            float last = -1f;
            for (int i = 0; i <= 100; i++)
            {
                float tone = PictureGrade.Tone(i / 100f);
                Assert.That(tone, Is.GreaterThan(last), "Heller bleibt heller");
                last = tone;
            }

            Assert.That(PictureGrade.Tone(0f), Is.Zero);
            Assert.That(PictureGrade.Tone(0.5f), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(PictureGrade.Tone(1f), Is.InRange(0.92f, 0.95f), "Weiß blendet nicht");
            Assert.That(PictureGrade.LinearTone(0.2140f), Is.EqualTo(0.2140f).Within(0.002f), "0,5 im Bild ist 0,214 linear");
            Assert.That(PictureGrade.Coolness(1f), Is.LessThan(PictureGrade.Coolness(0f) * 0.25f));
        }

        [Test]
        public void AmbientLightFollowsDistrictPowerRainAndGust()
        {
            FloorState floor = new TestWorld("#####", "#A.B#", "#####").Floor;
            var weather = floor.Weather;
            Calm(weather);
            float green = floor.Def.AmbientLight[1];
            byte lit = LightPainter.AmbientOf(floor, Scene, Scene.Power.LitFactor, 1f).G;
            byte dark = LightPainter.AmbientOf(floor, Scene, Scene.Power.DarkFactor, 1f).G;
            Assert.That(lit, Is.EqualTo(green * 255f * 0.95f * Scene.Lamps.AmbientFactor).Within(12f));
            Assert.That(dark, Is.EqualTo(lit * Scene.Power.DarkFactor / Scene.Power.LitFactor).Within(1.5f));
            weather.Gust = 1f;
            Assert.That(LightPainter.AmbientOf(floor, Scene, Scene.Power.LitFactor, 1f).G,
                Is.EqualTo(lit * (1f - Scene.Sky.GustDarkening)).Within(1.5f));
            weather.Gust = 0f;
            Rgba dry = LightPainter.AmbientOf(floor, Scene, 1f, 1f);
            weather.Rain = 1f;
            Rgba wet = LightPainter.AmbientOf(floor, Scene, 1f, 1f);
            Assert.That(wet.B - wet.R, Is.LessThan(dry.B - dry.R), "Regen nimmt dem Licht Farbe");
            Assert.That(wet.R + wet.G + wet.B, Is.LessThan((dry.R + dry.G + dry.B) * 0.9f));
        }

        [Test]
        public void ReturningPowerBrightensTheFloorAndFlashesOnce()
        {
            var world = new TestWorld("########", "#A.B.E.#", "########");
            var stage = new Stage(world);
            Calm(world.Floor.Weather);
            stage.Draw();
            byte before = stage.View.Ambient.G;
            world.Floor.Elevator.IsOpen = true;
            stage.Draw(new SimEvent(SimEventKind.ElevatorOpened));
            Assert.That(stage.Plan.Post.Flash, Is.GreaterThan(0f));
            for (int i = 0; i < 60 * (int)(Scene.Power.BlendSeconds + 1f); i++)
            {
                world.Step();
                Calm(world.Floor.Weather);
                stage.Draw();
            }

            Assert.That(stage.View.Ambient.G, Is.EqualTo(before * Scene.Power.LitFactor / Scene.Power.DarkFactor).Within(2f));
        }

        [Test]
        public void TheDimLampsOfTheForecourtStayDim()
        {
            GameApp app = AppOn(9, "e09_v01");
            FloorState floor = app.Session.Floor;
            float usual = floor.Level.Lights.Where(light => IsStreetLamp(floor, light)).Max(light => light.Intensity);
            LevelLight dim = floor.Level.Lights.First(light => IsStreetLamp(floor, light) && light.Intensity < usual * 0.6f);
            foreach (Player player in floor.Players)
            {
                MotionService.Teleport(player, dim.Position + new Vec2(0f, 50f));
            }

            FrameAfter(app, 90);
            LightDraw shown = app.Frame.View(0).Lights.First(light => Vec2.Distance(light.Position, dim.Position) < 1f);
            Assert.That(shown.Radius, Is.EqualTo(dim.RadiusPx));
            Assert.That(shown.Intensity, Is.LessThanOrEqualTo(dim.Intensity + 0.001f));
        }

        [Test]
        public void WithAFullBudgetTheNearestLampsWin()
        {
            GameApp app = AppOn(9, "e09_v01");
            FloorState floor = app.Session.Floor;
            FrameAfter(app, 5);
            ViewPlan view = app.Frame.View(0);
            view.Zoom *= 0.2f;
            view.Lights.Clear();
            new PlanBuilder(TestContent.Real, app.Sprites).Build(app.Frame, floor, 1f);
            var lamps = floor.Level.Lights.Where(light => IsStreetLamp(floor, light)).ToList();
            float[] shown = lamps.Where(lamp => view.Lights.Any(light => light.Position == lamp.Position))
                .Select(lamp => Vec2.Distance(lamp.Position, view.Center)).ToArray();
            float[] hidden = lamps.Where(lamp => view.VisibleWorld.Contains(lamp.Position)
                && view.Lights.All(light => light.Position != lamp.Position))
                .Select(lamp => Vec2.Distance(lamp.Position, view.Center)).ToArray();
            Assert.That(shown, Is.Not.Empty);
            Assert.That(hidden, Is.Not.Empty, "Das Bild zeigt mehr Lampen, als leuchten dürfen.");
            Assert.That(shown.Max(), Is.LessThanOrEqualTo(hidden.Min()));
        }

        [Test]
        public void RainDimsOnlyTheHalfOfTheBrotherOutside()
        {
            var map = new TestMap("############", "#..........#", "#.A......B.#", "#..........#", "############")
            {
                Weather = "{ \"outdoor\": true, \"roofedTileRects\": [[6, 0, 6, 5]] }"
            };
            FloorState floor = new TestWorld(map).Floor;
            Calm(floor.Weather);
            floor.Weather.Rain = 1f;
            Assert.That(floor.IsInside(floor.Players[0].Pos), Is.False);
            Assert.That(floor.IsInside(floor.Players[1].Pos), Is.True);
            var plan = new FramePlan();
            plan.Clear();
            plan.ViewCount = 2;
            for (int i = 0; i < 2; i++)
            {
                plan.View(i).Brother = i;
                plan.View(i).Center = floor.Players[i].Pos;
            }

            new PlanBuilder(TestContent.Db, new SpriteCatalog()).Build(plan, floor, 1f);
            Assert.That(plan.View(0).Ambient, Is.EqualTo(LightPainter.AmbientOf(floor, Scene, Scene.Power.DarkFactor, 1f)));
            Assert.That(plan.View(1).Ambient, Is.EqualTo(LightPainter.AmbientOf(floor, Scene, Scene.Power.DarkFactor, 0f)));
            Assert.That(plan.View(0).Ambient.G, Is.LessThan(plan.View(1).Ambient.G));
        }

        [Test]
        public void StreetLampsTakeTheirLightFromTheMapAndGoOutWhenDestroyed()
        {
            GameApp app = Outdoors(out Prop lamp);
            app.Session.Floor.PlayerList[0].Pos = lamp.Pos + new Vec2(40f, 40f);
            app.Session.Floor.PlayerList[1].Pos = lamp.Pos + new Vec2(-40f, 40f);
            FrameAfter(app, 90);
            LevelLight own = app.Session.Floor.Level.Lights.First(one => app.Session.Floor.FindProp(one.Prop) == lamp);
            ColorRgb color = own.Color;
            int before = LightsAt(app, lamp);
            Assert.That(before, Is.GreaterThan(0));
            LightDraw light = app.Frame.View(0).Lights.First(one => IsLampOf(one, lamp));
            Assert.That(light.Color, Is.EqualTo(new Rgba(color.R, color.G, color.B)));
            Assert.That(light.Radius, Is.EqualTo(own.RadiusPx));
            lamp.IsDestroyed = true;
            FrameAfter(app, 1);
            Assert.That(LightsAt(app, lamp), Is.EqualTo(before - 1));
        }

        [Test]
        public void NoSnowFallsOnABrotherInsideAHouse()
        {
            var stage = new Stage(new TestWorld("######", "#A.B.#", "######"));
            stage.World.Floor.Weather.Snow = 1f;
            stage.World.Floor.Weather.Fog = 1f;
            stage.Draw();
            Assert.That(stage.View.Weather.Strength, Is.EqualTo(0f));
            Assert.That(stage.View.Sprites.Any(draw => draw.Layer == SpriteLayer.Weather), Is.False);
        }

        [Test]
        public void FogKnowsTheBrothersAndCloudShadowsHangInTheWorld()
        {
            GameApp app = Outdoors(out _);
            WeatherState weather = app.Session.Floor.Weather;
            FrameAfter(app, 60);
            Calm(weather);
            weather.Fog = 1f;
            weather.Clouds = 1f;
            app.Update(new RawInput(), 0.0001f);
            ViewPlan view = app.Frame.View(0);
            Assert.That(view.Weather.Fog, Is.GreaterThan(0f), "Der Lauf muss im Freien beginnen");
            Assert.That(view.Weather.FirstBrother, Is.EqualTo(app.Session.Floor.Players[0].Pos), "Nahe den Brüdern bleibt die Sicht frei");
            Assert.That(view.Weather.SecondBrother, Is.EqualTo(app.Session.Floor.Players[1].Pos));
            Assert.That(view.Sprites.Count(draw => draw.Layer == SpriteLayer.Weather && draw.Sprite.Key == "fx/shadow"), Is.InRange(2, 40));
        }

        [Test]
        public void StreaksGrowOnWetFloor()
        {
            var weather = new WeatherState();
            Assert.That(WetFloor.WetnessOf(Scene.WetFloor, weather), Is.EqualTo(0f));
            weather.Fog = 1f;
            Assert.That(WetFloor.WetnessOf(Scene.WetFloor, weather), Is.EqualTo(Scene.WetFloor.FogWetness));
            weather.Rain = 1f;
            Assert.That(WetFloor.WetnessOf(Scene.WetFloor, weather), Is.EqualTo(1f));
        }

        [Test]
        public void ShortFlashesOfLightAreCapped()
        {
            Assert.That(LightPainter.FlashIntensity(Scene.Flicker, 1f, 1f), Is.EqualTo(Scene.Flicker.FlashLightFactor).Within(0.001f));
            Assert.That(LightPainter.FlashIntensity(Scene.Flicker, 50f, 1f), Is.EqualTo(Scene.Flicker.FlashLightMax));
            Assert.That(LightPainter.FlashIntensity(Scene.Flicker, 50f, 0.5f), Is.EqualTo(Scene.Flicker.FlashLightMax * 0.5f));
        }

        private static WeatherState StateOf(WeatherStateDef def)
        {
            return new WeatherState
            {
                Snow = def.Snow, Rain = def.Rain, Storm = def.Storm, Fog = def.Fog, Clouds = def.Clouds, Sun = def.Sun, Wind = def.Wind
            };
        }

        private static void Calm(WeatherState weather)
        {
            weather.Snow = weather.Rain = weather.Storm = weather.Fog = weather.Clouds = weather.Sun = weather.Gust = 0f;
            weather.LightFactor = 1f;
        }

        private static GameApp Outdoors(out Prop lamp)
        {
            var app = new GameApp(TestContent.Real, new MemorySaveStore(), null,
                new StartOptions { Seed = 3, StartFloor = 3, SkipsMenus = true });
            FrameAfter(app, 1);
            lamp = app.Session.Floor.Props.First(prop => prop.Def.Id == "streetlamp");
            return app;
        }

        private static GameApp AppOn(int floor, string level)
        {
            var app = new GameApp(TestContent.Real, new MemorySaveStore(), null,
                new StartOptions { Seed = 3, StartFloor = floor, Level = level, SkipsMenus = true });
            FrameAfter(app, 1);
            return app;
        }

        private static bool IsStreetLamp(FloorState floor, LevelLight light)
        {
            return floor.FindProp(light.Prop)?.Def.Id == "streetlamp";
        }

        private static void FrameAfter(GameApp app, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                app.Update(new RawInput(), 1f / 60f);
            }
        }

        private static bool IsLampOf(LightDraw light, Prop lamp)
        {
            return Vec2.Distance(light.Position, lamp.Pos) < 100f && light.Radius > 100f;
        }

        private static int LightsAt(GameApp app, Prop lamp)
        {
            return app.Frame.View(0).Lights.Count(one => IsLampOf(one, lamp));
        }
    }
}
