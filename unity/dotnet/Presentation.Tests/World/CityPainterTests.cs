using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, was man von der lebenden Stadt sieht: Tanzfläche, Glücksautomat und den Strahl der Feuerwehr.</summary>
    public sealed class CityPainterTests
    {
        [Test]
        public void TheDanceFloorGlowsAndChangesSlowly()
        {
            LevelDef level = TestContent.Real.Levels.All.First(def => def.Zones.Any(zone => zone.Kind == ZoneKind.DanceFloor));
            GameSession session = GameSession.StartRun(TestContent.Real,
                new RunSetup(3, "tank", "runner", startFloor: level.Floor, level: level.Id));
            LevelZone zone = level.Zones.First(found => found.Kind == ZoneKind.DanceFloor);
            var builder = new PlanBuilder(TestContent.Real, new SpriteCatalog());
            Vec2 middle = zone.Position + new Vec2(zone.WidthPx, zone.HeightPx) * 0.5f;
            Rgba[] before = Tiles(builder, session, middle);
            Assert.That(before.Length, Is.GreaterThanOrEqualTo(2));
            session.Step(default);
            Rgba[] next = Tiles(builder, session, middle);
            for (int i = 0; i < before.Length; i++)
            {
                Assert.That(System.Math.Abs(before[i].R - next[i].R), Is.LessThan(6), "Kein Flackern von Bild zu Bild.");
            }
        }

        [Test]
        public void EverySlotPictureExists()
        {
            foreach (string sprite in TestContent.Real.Props["slot"].Sprites)
            {
                Assert.That(TestContent.Real.Sprites.Sprites.Any(def => def.Id == sprite), Is.True, sprite);
            }
        }

        // So breit darf die Aktionszeile im geteilten Bild sein (ServicePromptTests), samt Preis und fehlenden Credits.
        [TestCase("stations.bless", " (280 Credits): Es fehlen 280 Credits")]
        [TestCase("stations.slot", " (25 Credits): Es fehlen 25 Credits")]
        [TestCase("stations.donate_singers", " (10 Credits): Es fehlen 10 Credits")]
        public void ThePromptsOfTheCityFit(string key, string rest)
        {
            // Lange Zeilen werden kleiner geschrieben, aber nie unter die lesbare Größe.
            string text = "[E] halten: " + new UiTexts(TestContent.Real).Get(key) + rest;
            Assert.That(TextFit.Width(text, TextFit.MinFontSize), Is.LessThanOrEqualTo(584f));
        }

        [Test]
        public void TheHoseIsVisibleOnlyWhileTheyPutTheFireOut()
        {
            string[] rows =
            {
                "##############################", "#............................#", "#.A..........................#",
                "#.B..........................#", "#............................#", "#.......####......####.......#",
                "#.......####......####.......#", "#.......####......####.......#", "#............................#",
                "#............................#", "#............................#", "#............................#",
                "#...........................E#", "##############################"
            };
            var world = new TestWorld(new TestMap(rows) { IsOutdoor = true });
            world.Floor.Stations.Incident.NextLeft = 10000f;
            Assert.That(StreetLife.TryStart(world.Context, world.Floor.Stations.Incident, IncidentKind.Fire), Is.True);
            world.Step();
            var stage = new Stage(world) { Look = world.Floor.City.Fire.Pos };
            stage.Draw();
            Assert.That(Jets(stage), Is.Zero);
            Assert.That(world.StepUntil(() => world.Floor.City.Sprayers.Count > 0, 40f), Is.True);
            stage.Draw();
            Assert.That(Jets(stage), Is.EqualTo(world.Floor.City.Sprayers.Count));
            Assert.That(world.StepUntil(() => world.Floor.City.Fire == null, 40f), Is.True);
            stage.Draw();
            Assert.That(Jets(stage), Is.Zero);
        }

        private static int Jets(Stage stage)
        {
            return stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.Effect && draw.Color.R == 150 && draw.Color.G == 210
                && draw.Size.X > 30f);
        }

        private static Rgba[] Tiles(PlanBuilder builder, GameSession session, Vec2 look)
        {
            var plan = new FramePlan();
            plan.Clear();
            plan.View(0).Center = look;
            plan.View(0).Zoom = 1f;
            builder.Build(plan, session.Floor, 1f);
            return plan.View(0).Sprites.Where(draw => draw.Layer == SpriteLayer.Decal && draw.Size.X == 42f && draw.Size.Y == 42f)
                .Select(draw => draw.Color).ToArray();
        }
    }
}
