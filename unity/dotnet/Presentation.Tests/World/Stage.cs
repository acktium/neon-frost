using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Feedback;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Baut zu einer Testwelt das Bild: Planbauer, Rückmeldung und eine Kamera, die auf einen Punkt schaut.</summary>
    internal sealed class Stage
    {
        public const float FrameSeconds = 1f / 60f;
        private static readonly SimEvent[] Nothing = new SimEvent[0];

        public Stage(TestWorld world, ContentDb content = null)
        {
            World = world;
            Content = content ?? TestContent.Db;
            Builder = new PlanBuilder(Content, Sprites);
            Feedback = new FeedbackDirector(Content, Builder);
            Settings = new AppSettings(Content);
            Look = world.Floor.Map.Bounds.Center;
            Draw();
        }

        public TestWorld World { get; }
        public ContentDb Content { get; }
        public SpriteCatalog Sprites { get; } = new SpriteCatalog();
        public PlanBuilder Builder { get; }
        public FeedbackDirector Feedback { get; }
        public AppSettings Settings { get; }
        public CameraShake Shake { get; } = new CameraShake();
        public DeviceSeats Seats { get; } = new DeviceSeats();
        public RumblePlan Rumble { get; } = new RumblePlan();
        public FramePlan Plan { get; } = new FramePlan();

        /// <summary>Bildmitte in der Welt.</summary>
        public Vec2 Look { get; set; }

        public float Zoom { get; set; } = 1f;
        public ViewPlan View => Plan.View(0);

        /// <summary>Baut ein Bild und wertet vorher diese Ereignisse aus.</summary>
        public void Draw(IReadOnlyList<SimEvent> events = null, float alpha = 1f)
        {
            Plan.Clear();
            Feedback.Apply(events ?? Nothing, World.Floor, Settings, Seats, Shake, Rumble, FrameSeconds);
            View.Center = Look;
            View.Zoom = Zoom;
            Builder.Build(Plan, World.Floor, alpha);
        }

        /// <summary>Zeichnet ein einzelnes Ereignis.</summary>
        public void Draw(SimEvent happened)
        {
            Draw(new[] { happened });
        }

        public IEnumerable<SpriteDraw> Shown(string keyStart)
        {
            return View.Sprites.Where(draw => draw.Sprite.Key.StartsWith(keyStart, System.StringComparison.Ordinal));
        }
    }
}
