using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Bühne für HUD-Tests: startet eine Partie, zeichnet das HUD und nennt, was darin steht.</summary>
    public abstract class HudStage
    {
        protected static readonly SimEvent[] Nothing = System.Array.Empty<SimEvent>();

        protected GameSession _session;
        protected HudPainter _hud;
        protected DeviceSeats _seats;
        protected FramePlan _plan;

        protected FloorState Floor => _session.Floor;
        protected Player Big => Floor.PlayerOf(BrotherId.Big);
        protected Player Small => Floor.PlayerOf(BrotherId.Small);

        [SetUp]
        public void SetUp()
        {
            Start("tank", "hacker", 1);
        }

        protected void Start(string big, string small, int floor, bool keepHud = false, ulong seed = 3)
        {
            // Im Turm die oberste Etage: dort, wo der Boss wartet.
            int stage = TestContent.Real.Floors.All[floor - 1].LastStage;
            _session = GameSession.StartRun(TestContent.Real, new RunSetup(seed, big, small, startFloor: floor, startStage: stage));
            Small.Pos = Big.Pos + new Vec2(-90f, 0f);
            _plan = new FramePlan();
            _plan.View(0).Center = Big.Pos;
            if (keepHud)
            {
                return;
            }

            var settings = new AppSettings(TestContent.Real);
            var texts = new UiTexts(TestContent.Real);
            SpriteCatalog sprites = AllSprites();
            _seats = new DeviceSeats();
            _seats.AssignKeyboard(0);
            _seats.AssignPad(1, 4);
            _hud = new HudPainter(TestContent.Real, new HudIcons(TestContent.Real, sprites), texts,
                new KeyNames(texts, settings), settings);
        }

        protected static SpriteCatalog AllSprites()
        {
            var sprites = new SpriteCatalog();
            foreach (Core.Defs.Assets.SpriteDef sprite in TestContent.Real.Sprites.Sprites)
            {
                sprites.Add(sprite.Id);
            }

            return sprites;
        }

        // Räumt alles Alte weg, spielt ein Ereignis ab und nennt, was danach in der Mitte steht.
        protected string ToastAfter(SimEvent happened)
        {
            Settle();
            _hud.Toasts.Clear();
            Paint(new[] { happened }, 0.01f);
            return _hud.Toasts.Current;
        }

        protected int BarsAbove(Player player)
        {
            RectF figure = HudLayout.FigureOf(_plan.View(0), player.Pos);
            return _plan.Ui.Count(item => item.Kind == UiKind.Bar && item.Rect.Bottom <= figure.Top && item.Rect.Bottom > figure.Top - 60f
                && System.MathF.Abs(item.Rect.Center.X - figure.Center.X) < 1f);
        }

        protected IEnumerable<string> Texts()
        {
            return _plan.Ui.Where(item => item.Kind == UiKind.Text).Select(item => item.Content);
        }

        protected void Settle()
        {
            for (int i = 0; i < 8; i++)
            {
                Paint(Nothing, 1f);
            }
        }

        protected void Paint(IReadOnlyList<SimEvent> events, float deltaSeconds)
        {
            _plan.Ui.Clear();
            _hud.Paint(new HudInput { Session = _session, Plan = _plan, Seats = _seats, Events = events, DeltaSeconds = deltaSeconds });
        }
    }
}
