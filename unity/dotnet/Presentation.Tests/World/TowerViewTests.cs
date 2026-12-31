using System.Linq;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Tests.Ui;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft die Aussicht vom Turm: nur auf Etagen mit Balkon, nie über dem Spielfeld, wenige Bilder.</summary>
    public sealed class TowerViewTests
    {
        private const string Start = "world/tower_view_";
        private const int MostDraws = 12;

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void TheCityEndsAtTheBalconyAndCostsFewPictures(int stage)
        {
            AppDriver game = OnStage(stage);
            LevelZone balcony = game.Session.Floor.Level.Zones.Single(zone => zone.Kind == ZoneKind.Balcony);
            foreach (Player player in game.Session.Floor.Players)
            {
                player.Pos = balcony.Position + new Vec2(balcony.WidthPx * 0.5f, balcony.HeightPx * 0.6f);
            }

            game.Wait(1.5f);
            ViewPlan view = game.App.Frame.View(0);
            SpriteDraw[] city = view.Sprites.Where(IsCity).ToArray();
            Assert.That(city, Is.Not.Empty);
            Assert.That(view.Sprites.Count(draw => IsCity(draw) || draw.Layer == SpriteLayer.GroundMark), Is.LessThanOrEqualTo(MostDraws));
            foreach (SpriteDraw draw in city)
            {
                Assert.That(draw.Layer, Is.EqualTo(SpriteLayer.GroundMark), "unter allen Figuren");
                Assert.That(draw.Position.Y + draw.Size.Y, Is.EqualTo(balcony.Position.Y), "endet an der Kante");
            }

            // Lückenlos über die ganze Breite, in beiden Reihen.
            RectF seen = view.VisibleWorld;
            foreach (IGrouping<string, SpriteDraw> row in city.GroupBy(draw => draw.Sprite.Key))
            {
                Assert.That(row.Min(draw => draw.Position.X), Is.LessThanOrEqualTo(seen.Left), row.Key);
                Assert.That(row.Max(draw => draw.Position.X + draw.Size.X), Is.GreaterThanOrEqualTo(seen.Right), row.Key);
            }
        }

        [Test]
        public void TheTopHasNoBalconyAndNoView()
        {
            Assert.That(OnStage(5).App.Frame.View(0).Sprites.Any(IsCity), Is.False);
        }

        private static bool IsCity(SpriteDraw draw)
        {
            return draw.Sprite.Key != null && draw.Sprite.Key.StartsWith(Start);
        }

        private static AppDriver OnStage(int stage)
        {
            return new AppDriver(start: new StartOptions
            {
                Seed = 1, StartFloor = TestContent.Real.Tuning.Run.FloorCount, StartStage = stage, BigClass = "tank", SmallClass = "runner",
                SkipsMenus = true
            }, content: TestContent.Real);
        }
    }
}
