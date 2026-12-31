using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft das HUD: vollständig, lesbar, im Split je Hälfte, und nie über einem Bruder, dem Aufzug oder einem Ziel.</summary>
    public sealed class HudTests
    {
        private const float Frame60 = 1f / 60f;
        private static readonly SimEvent[] Nothing = System.Array.Empty<SimEvent>();

        private GameSession _session;
        private FloorState _floor;
        private HudPainter _hud;
        private DeviceSeats _seats;

        [SetUp]
        public void SetUp()
        {
            _session = GameSession.StartRun(TestContent.Db, new RunSetup(3, TestContent.Class, TestContent.Class));
            _floor = _session.Floor;
            var settings = new AppSettings(TestContent.Db);
            var texts = new UiTexts(TestContent.Db);
            var sprites = new SpriteCatalog();
            foreach (Core.Defs.Assets.SpriteDef sprite in TestContent.Db.Sprites.Sprites)
            {
                sprites.Add(sprite.Id);
            }

            _seats = new DeviceSeats();
            _seats.AssignKeyboard(0);
            _seats.AssignPad(1, 4);
            _hud = new HudPainter(TestContent.Db, new HudIcons(TestContent.Db, sprites), texts, new KeyNames(texts, settings), settings);
        }

        // Rastert das ganze Bild ab: Wo ein Bruder auch steht, jede Anzeige über ihm ist durchsichtig.
        [Test]
        public void NothingOpaqueLiesOverABrotherWhereverHeStands()
        {
            FramePlan plan = SharedPlan();
            for (int x = 40; x < ViewPlan.LogicalWidth; x += 80)
            {
                for (int y = 40; y < ViewPlan.LogicalHeight; y += 60)
                {
                    Place(BrotherId.Big, plan.View(0), new Vec2(x, y));
                    Place(BrotherId.Small, plan.View(0), new Vec2(ViewPlan.LogicalWidth - x, y));
                    Settle(plan);
                    foreach (Player player in _floor.Players)
                    {
                        AssertFree(plan.Ui, HudLayout.FigureOf(plan.View(0), player.Pos), "Bruder bei " + x + "/" + y);
                    }
                }
            }
        }

        [Test]
        public void OpenElevatorAndOpenTargetsStayVisible()
        {
            FramePlan plan = SharedPlan();
            ViewPlan view = plan.View(0);
            RectF[] areas = { HudLayout.Run, HudLayout.Objective, HudLayout.PanelOf(plan, 0, 0), HudLayout.PanelOf(plan, 1, 0) };
            foreach (RectF area in areas)
            {
                _floor.Elevator.IsOpen = true;
                _floor.Elevator.Pos = view.LogicalToWorld(area.Center);
                Settle(plan);
                AssertFree(plan.Ui, HudLayout.FigureOf(view, _floor.Elevator.Pos), "Aufzug");
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EachHalfCarriesTheBoxOfItsOwnBrother(bool isStacked)
        {
            FramePlan plan = SplitPlan(firstBrother: 1, isStacked);
            RectF big = HudLayout.PanelOf(plan, 0, 0);
            RectF small = HudLayout.PanelOf(plan, 1, 0);
            Assert.That(Contains(plan.ViewOf(0).LogicalRect, big), Is.True);
            Assert.That(Contains(plan.ViewOf(1).LogicalRect, small), Is.True);
            Assert.That(isStacked ? small.Bottom < big.Top : small.Right < big.Left, Is.True, "Milo hat hier die erste Hälfte");
            Settle(plan);
            TextTests.Check(plan.Ui, "Split");
        }

        [Test]
        public void FixedPanelsNeverOverlapEachOther()
        {
            foreach (FramePlan plan in new[] { SharedPlan(), SplitPlan(0), SplitPlan(0, isStacked: true) })
            {
                RectF[] areas =
                {
                    HudLayout.Objective, HudLayout.Run, HudLayout.Boss, HudLayout.Toast, HudLayout.PanelOf(plan, 0, 0),
                    HudLayout.PanelOf(plan, 1, 0)
                };
                for (int i = 0; i < areas.Length; i++)
                {
                    for (int j = i + 1; j < areas.Length; j++)
                    {
                        Assert.That(areas[i].Overlaps(areas[j]), Is.False, i + " und " + j);
                    }
                }
            }
        }

        [Test]
        public void EveryStateOfABrotherIsReadable()
        {
            FramePlan plan = SharedPlan();
            Player big = _floor.PlayerOf(BrotherId.Big);
            big.MaxShield = 50f;
            big.Shield = 20f;
            _session.Run.Credits = 99999;
            _session.Run.Chips = 5;
            _floor.PlayerOf(BrotherId.Small).Mode = PlayerMode.Downed;
            _floor.PlayerOf(BrotherId.Small).ModeLeft = 12f;
            Settle(plan);
            TextTests.Check(plan.Ui, "HUD");
            Assert.That(Texts(plan).Any(text => text.Contains("99")), Is.True, "Credits");
            string icon = TestContent.Db.Weapons[TestContent.Gun].Icon;
            Assert.That(plan.Ui.Any(item => item.Kind == UiKind.Sprite && item.Image.Key == icon), Is.True, "Waffe");
        }

        [Test]
        public void EveryWeaponItemAndClassFitsTheBox()
        {
            FramePlan plan = SharedPlan();
            foreach (Core.Defs.ClassDef playable in TestContent.Db.Classes.All)
            {
                _session = GameSession.StartRun(TestContent.Db, new RunSetup(3, playable.Id, playable.Id));
                _floor = _session.Floor;
                Settle(plan);
                TextTests.Check(plan.Ui, playable.Id);
            }
        }

        [Test]
        public void MarkerPointsToTheElevatorOnlyWhileItIsOutOfView()
        {
            FramePlan plan = SharedPlan();
            ViewPlan view = plan.View(0);
            Place(BrotherId.Big, view, new Vec2(600f, 360f));
            Place(BrotherId.Small, view, new Vec2(680f, 360f));
            _floor.Elevator.IsOpen = true;
            _floor.Elevator.Pos = view.LogicalToWorld(new Vec2(4000f, 360f));
            Settle(plan);
            Assert.That(Texts(plan).Count(text => text.EndsWith(" m")), Is.EqualTo(1));
            _floor.Elevator.Pos = view.LogicalToWorld(new Vec2(900f, 360f));
            Settle(plan);
            Assert.That(Texts(plan).Count(text => text.EndsWith(" m")), Is.EqualTo(0));
        }

        /// <summary>Im Modus "Nie geteilt" hält das Bild einen Bruder fest; ein kurzer Pfeil zeigt ihm, zu wem er zurück muss.</summary>
        [Test]
        public void HeldBackShowsAnArrowTowardsTheOtherBrotherForAMoment()
        {
            FramePlan plan = SharedPlan();
            Place(BrotherId.Big, plan.View(0), new Vec2(700f, 360f));
            Place(BrotherId.Small, plan.View(0), new Vec2(500f, 360f));
            Player held = _floor.PlayerOf(BrotherId.Big);
            Settle(plan);
            Assert.That(ArrowOf(plan, held), Is.Empty);
            Paint(plan, new[] { new SimEvent(SimEventKind.HeldBack, held.Id, pos: held.Pos) }, 0.01f);
            UiItem[] dots = ArrowOf(plan, held);
            Assert.That(dots.Length, Is.EqualTo(6));
            Assert.That(dots.All(dot => dot.Rect.Center.X < 700f), Is.True, "Milo steht links von ihm.");
            Assert.That(ArrowOf(plan, _floor.PlayerOf(BrotherId.Small)), Is.Empty);
            Paint(plan, System.Array.Empty<SimEvent>(), TestContent.Db.Tuning.Hud.HeldBackSeconds);
            Assert.That(ArrowOf(plan, held), Is.Empty);
        }

        /// <summary>Über hellem Schnee wäre die blasse Schrift sonst nicht zu lesen.</summary>
        [Test]
        public void TheDistanceStandsOnADarkPlate()
        {
            FramePlan plan = SharedPlan();
            _floor.Elevator.IsOpen = true;
            _floor.Elevator.Pos = plan.View(0).LogicalToWorld(new Vec2(4000f, 360f));
            Settle(plan);
            UiItem[] labels = plan.Ui.Where(item => item.Kind == UiKind.Text && item.Content.EndsWith(" m")).ToArray();
            Assert.That(labels, Is.Not.Empty);
            foreach (UiItem label in labels)
            {
                Assert.That(plan.Ui.TakeWhile(item => !item.Equals(label)).Any(item => item.Kind == UiKind.Panel && item.Color.A > 80
                    && item.Rect.Contains(label.Rect.Center)), Is.True, label.Content);
            }
        }

        [Test]
        public void MarkersStayClearOfTheMap()
        {
            FramePlan plan = SharedPlan();
            ViewPlan view = plan.View(0);
            RectF map = new MinimapPainter().AreaOf(_floor);
            _floor.Elevator.IsOpen = true;
            for (int y = -4000; y <= 4000; y += 400)
            {
                _floor.Elevator.Pos = view.LogicalToWorld(new Vec2(5000f, y));
                Settle(plan);
                foreach (UiItem item in plan.Ui.Where(item => item.Kind == UiKind.Text && item.Content.EndsWith(" m")))
                {
                    Assert.That(item.Rect.Overlaps(map), Is.False, "Ziel bei " + y);
                }
            }
        }

        [Test]
        public void RefusalAppearsAtTheBrotherAndGoesAgain()
        {
            FramePlan plan = SharedPlan();
            string key = TestContent.Db.Texts.Keys.First(name => name.StartsWith("notices."));
            Paint(plan, Nothing, Frame60);
            var refused = new SimEvent(SimEventKind.Refused, _floor.PlayerOf(BrotherId.Small).Id, key: key);
            Paint(plan, new[] { refused }, Frame60);
            RectF panel = HudLayout.PanelOf(plan, 1, 0);
            Assert.That(plan.Ui.Any(item => item.Kind == UiKind.Text && item.Rect.Bottom <= panel.Top && item.Rect.Left >= panel.Left
                && item.Rect.Bottom > panel.Top - 30f), Is.True);
            Paint(plan, Nothing, 5f);
            Assert.That(plan.Ui.Any(item => item.Kind == UiKind.Text && item.Rect.Bottom <= panel.Top && item.Rect.Left >= panel.Left
                && item.Rect.Bottom > panel.Top - 30f), Is.False);
        }

        private static FramePlan SharedPlan()
        {
            var plan = new FramePlan();
            plan.View(0).Center = new Vec2(900f, 700f);
            return plan;
        }

        private static FramePlan SplitPlan(int firstBrother, bool isStacked = false)
        {
            var plan = new FramePlan { ViewCount = 2, SplitBlend = 1f };
            for (int i = 0; i < 2; i++)
            {
                ViewPlan view = plan.View(i);
                view.Brother = i == 0 ? firstBrother : 1 - firstBrother;
                view.Screen = isStacked ? new RectF(0f, i * 0.5f, 1f, 0.5f) : new RectF(i * 0.5f, 0f, 0.5f, 1f);
                view.Center = new Vec2(900f + i * 900f, 700f);
            }

            return plan;
        }

        private static void AssertFree(IEnumerable<UiItem> ui, RectF figure, string where)
        {
            foreach (UiItem item in ui)
            {
                bool isSolid = item.Kind == UiKind.Panel || item.Kind == UiKind.Bar;
                if (isSolid && item.Rect.Overlaps(figure))
                {
                    Assert.That(item.Color.A, Is.LessThanOrEqualTo(255 * HudStyle.CoveredAlpha + 1f), where + ": " + item.Rect);
                }
            }
        }

        private static bool Contains(RectF outer, RectF inner)
        {
            return inner.Left >= outer.Left && inner.Right <= outer.Right && inner.Top >= outer.Top && inner.Bottom <= outer.Bottom;
        }

        private static IEnumerable<string> Texts(FramePlan plan)
        {
            return plan.Ui.Where(item => item.Kind == UiKind.Text).Select(item => item.Content);
        }

        private void Place(BrotherId brother, ViewPlan view, Vec2 logical)
        {
            Player player = _floor.PlayerOf(brother);
            player.Pos = view.LogicalToWorld(logical);
            player.PrevPos = player.Pos;
        }

        // Lässt Name der Ebene, Überblendungen und erste Meldungen vergehen.
        private static UiItem[] ArrowOf(FramePlan plan, Player player)
        {
            Rgba color = HudStyle.OfBrother((int)player.Brother);
            float size = 6f * plan.View(0).Zoom;
            return plan.Ui.Where(item => item.Kind == UiKind.Panel && System.MathF.Abs(item.Rect.Width - size) < 0.01f
                && System.MathF.Abs(item.Rect.Height - size) < 0.01f && item.Color.R == color.R && item.Color.G == color.G
                && item.Color.B == color.B).ToArray();
        }

        private void Settle(FramePlan plan)
        {
            for (int i = 0; i < 6; i++)
            {
                Paint(plan, Nothing, 1f);
            }
        }

        private void Paint(FramePlan plan, IReadOnlyList<SimEvent> events, float deltaSeconds)
        {
            plan.Ui.Clear();
            _hud.Paint(new HudInput
            {
                Session = _session, Plan = plan, Seats = _seats, Events = events, DeltaSeconds = deltaSeconds
            });
        }
    }
}
