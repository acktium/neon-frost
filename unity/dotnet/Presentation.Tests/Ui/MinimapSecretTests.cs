using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft den Rahmen um den verratenen Geheimraum auf der kleinen Karte.</summary>
    public sealed class MinimapSecretTests
    {
        private static readonly Rgba Pink = new Rgba(255, 120, 220);

        [Test]
        public void SecretRoomIsFramedOnlyBetweenHintAndDiscovery()
        {
            FloorState floor = GameSession.StartRun(TestContent.Real, new RunSetup(3, "runner", "ghost")).Floor;
            Assert.That(floor.Level.Rooms.Any(room => room.Kind == RoomKind.Secret), Is.True);
            var map = new MinimapPainter();
            Assert.That(FrameOf(map, floor), Is.Empty);
            floor.IsSecretKnown = true;
            RectF area = map.AreaOf(floor);
            List<UiItem> frame = FrameOf(map, floor);
            Assert.That(frame.Count, Is.EqualTo(4));
            Assert.That(frame.All(line => line.Rect.Left >= area.Left && line.Rect.Right <= area.Right + 0.01f
                && line.Rect.Top >= area.Top && line.Rect.Bottom <= area.Bottom + 0.01f), Is.True);
            floor.IsSecretFound = true;
            Assert.That(FrameOf(map, floor), Is.Empty);
        }

        private static List<UiItem> FrameOf(MinimapPainter map, FloorState floor)
        {
            var ui = new List<UiItem>();
            map.Paint(ui, new FramePlan(), floor);
            return ui.Where(item => item.Color.Equals(Pink)).ToList();
        }
    }
}
