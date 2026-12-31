using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft die Fahrt zwischen den Etagen des End Towers und wo die Oberfläche die Etage nennt.</summary>
    public sealed class ElevatorTests
    {
        private static FloorDef Tower => TestContent.Db.Floors.All[TestContent.Db.Tuning.Run.FloorCount - 1];
        private static float Ride => TestContent.Db.Tuning.Menu.RideSeconds;

        [Test]
        public void RideTakesItsTimeAndShowsEveryLine([Range(1, 4)] int from)
        {
            AppDriver game = InTheElevator(from);
            IReadOnlyList<string> lines = TestContent.Db.Texts.All("dialogs.ride_" + from);
            Assert.That(lines.Count, Is.EqualTo(3));
            for (int i = 0; i < lines.Count; i++)
            {
                Assert.That(game.Shows(lines[i]), Is.True, lines[i]);
                TextTests.Check(game.App.Frame.Ui, "Aufzug " + from);
                game.Wait(Ride / lines.Count - (i == lines.Count - 1 ? 0.4f : 0f));
            }

            Assert.That(game.App.Screen, Is.InstanceOf<ElevatorScreen>());
            Assert.That(game.Shows(Tower.Name + ", Etage " + (from + 1) + " von 5"), Is.True);
            game.Wait(0.8f);
            Assert.That(game.App.Screen, Is.Null);
            Assert.That(game.Session.Floor.Stage, Is.EqualTo(from + 1));
        }

        [Test]
        public void BothMustSkip()
        {
            AppDriver game = InTheElevator(1);
            game.Wait(TestContent.Db.Tuning.Menu.RideLockSeconds);
            game.Tap(GameKey.Enter);
            Assert.That(game.App.Screen, Is.InstanceOf<ElevatorScreen>(), "Milo will das Gespräch noch hören.");
            Assert.That(game.Shows("Kai will weiter"), Is.True);
            game.Tap(PadButtons.B);
            Assert.That(game.App.Screen, Is.Null);
            Assert.That(game.Session.Floor.Stage, Is.EqualTo(2));
        }

        [Test]
        public void NobodySkipsWithTheSamePressThatOpenedTheDoor()
        {
            AppDriver game = InTheElevator(1);
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            Assert.That(game.App.Screen, Is.InstanceOf<ElevatorScreen>());
        }

        [Test]
        public void WhoPlaysAloneOrMissesTheGamepadIsNotStuck()
        {
            AppDriver alone = InTheElevator(1, small: "");
            alone.Wait(TestContent.Db.Tuning.Menu.RideLockSeconds);
            alone.Tap(GameKey.Enter);
            Assert.That(alone.App.Screen, Is.Null);

            AppDriver unplugged = InTheElevator(1);
            unplugged.SetPad(false);
            unplugged.Wait(TestContent.Db.Tuning.Menu.RideLockSeconds);
            unplugged.Tap(GameKey.Enter);
            Assert.That(unplugged.App.Screen, Is.Not.InstanceOf<ElevatorScreen>());
        }

        [Test]
        public void CitySinksAndBurnsMoreWithEveryRide()
        {
            var services = new ScreenServices(TestContent.Real, new AppSettings(TestContent.Real), new DeviceSeats(), AllSprites());
            RunState run = InTheElevator(1).Session.Run;
            float lift = float.MaxValue;
            float fire = -1f;
            for (int to = 2; to <= Tower.LastStage; to++)
            {
                var scene = new ElevatorScene(services, run, Tower, to);
                Assert.That(scene.LiftAt(0f), Is.EqualTo(to == 2 ? scene.LiftAt(0f) : lift).Within(0.01f), "ohne Sprung");
                Assert.That(scene.LiftAt(1f), Is.LessThan(scene.LiftAt(0f)));
                Assert.That(scene.FireAt(1f), Is.GreaterThan(scene.FireAt(0f)));
                Assert.That(scene.FireAt(0f), Is.GreaterThanOrEqualTo(fire));
                lift = scene.LiftAt(1f);
                fire = scene.FireAt(1f);
                for (float way = 0f; way <= 1f; way += 0.05f)
                {
                    var ui = new List<UiItem>();
                    scene.Paint(ui, way, way * 7f);
                    Assert.That(ui.All(item => item.Rect.Left >= 0f && item.Rect.Right <= ViewPlan.LogicalWidth && item.Rect.Top >= 0f
                        && item.Rect.Bottom <= ViewPlan.LogicalHeight), Is.True, "Etage " + to + " bei " + way);
                }
            }
        }

        [Test]
        public void HudAndPauseNameTheStage()
        {
            var game = new AppDriver(start: new StartOptions { Seed = 5, StartFloor = Tower.Number, StartStage = 2, SkipsMenus = true });
            string place = Tower.Name + ", Etage 2 von 5";
            Assert.That(game.Texts.Count(text => text == place), Is.EqualTo(2), "Schild und Karte");
            Assert.That(game.Shows("Sicherheitsring"), Is.True);
            game.Wait(8f);
            Assert.That(game.Shows(place), Is.True, "unter der Karte bleibt es stehen");
            game.Tap(GameKey.Escape);
            Assert.That(game.Shows("Etage neu starten"), Is.True);
            TextTests.Check(game.App.Frame.Ui, "Pause im Turm");
        }

        [Test]
        public void RideIsSavedAsTheNextStage()
        {
            AppDriver game = InTheElevator(2);
            Assert.That(game.Saves.TryLoad(SaveNames.Run, out string text), Is.True);
            Assert.That(SaveGame.TryRead(TestContent.Db, text, out SaveGame save, out _), Is.True);
            Assert.That(save.Stage, Is.EqualTo(3));
        }

        private static SpriteCatalog AllSprites()
        {
            var sprites = new SpriteCatalog();
            foreach (Core.Defs.Assets.SpriteDef sprite in TestContent.Real.Sprites.Sprites)
            {
                sprites.Add(sprite.Id);
            }

            return sprites;
        }

        private static AppDriver InTheElevator(int stage, string small = "ghost")
        {
            var start = new StartOptions
            {
                Seed = 5, StartFloor = Tower.Number, StartStage = stage, SmallClass = small, SkipsMenus = true
            };
            var game = new AppDriver(start: start);
            game.Session.Floor.Outcome = FloorOutcome.Completed;
            for (int i = 0; i < 60 && !(game.App.Screen is ElevatorScreen); i++)
            {
                game.Frame();
            }

            game.Frame();
            Assert.That(game.App.Screen, Is.InstanceOf<ElevatorScreen>());
            return game;
        }
    }
}
