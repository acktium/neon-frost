using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Erzählt vor dem allerersten Lauf, worum es geht. Bestätigen zeigt die nächste Zeile, Zurück überspringt alles; danach
    /// beginnt der Lauf.
    /// </summary>
    public sealed class IntroScreen : Screen
    {
        private const float BarHeight = 54f;

        private readonly Dialogue _story;
        private readonly string _hint;

        public IntroScreen(ScreenServices services) : base(services)
        {
            _story = new Dialogue(services.Texts.All("dialogs.intro"), services.Content.Tuning.Menu);
            _hint = ScreenArt.SkipHint(services);
        }

        public override void Paint(List<UiItem> ui)
        {
            ScreenArt.Backdrop(ui, Services, 70);
            var band = new RectF(20f, 150f, 1240f, 420f);
            ui.Add(UiItem.Sprite(band, Services.Icons.Band, new Rgba(4, 7, 17)));
            ui.Add(UiItem.Sprite(band, Services.Icons.Band, new Rgba(4, 7, 17)));
            _story.Paint(ui, new RectF(140f, 216f, 1000f, 288f), rowHeight: 48f);
            ScreenArt.Letterbox(ui, BarHeight);
            ui.Add(TextFit.Line(new RectF(140f, ViewPlan.LogicalHeight - BarHeight, 1000f, BarHeight), _hint, HudStyle.NormalFont,
                HudStyle.Dim, UiAlign.Center));
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            _story.Update(input.Shared, input.DeltaSeconds);
            return _story.IsDone ? FlowStep.EndIntro : FlowStep.None;
        }
    }
}
