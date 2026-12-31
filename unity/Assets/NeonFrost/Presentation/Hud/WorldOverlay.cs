using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Bündelt alle Anzeigen, die an einem Ort der Welt hängen: Schilder, Aufzug, Balken über den Brüdern,
    /// Zielklammer, gespürte Feinde und Leine. Keine davon liegt undurchsichtig über einem Bruder oder Ziel.
    /// </summary>
    public sealed class WorldOverlay
    {
        private readonly ServiceSigns _signs;
        private readonly ElevatorSign _elevator;
        private readonly BrotherGauges _gauges;
        private readonly WallSense _sense = new WallSense();
        private readonly HackBracket _hack;
        private readonly LeashArrow _leash;

        public WorldOverlay(ContentDb content, UiTexts texts)
        {
            _signs = new ServiceSigns(texts);
            _elevator = new ElevatorSign(texts);
            _gauges = new BrotherGauges(content.Tuning.Hud);
            _hack = new HackBracket(texts);
            _leash = new LeashArrow(content.Tuning.Hud);
        }

        /// <summary>Neue Ebene: nichts vom alten Ort bleibt stehen.</summary>
        public void Clear()
        {
            _leash.Clear();
        }

        public void Paint(List<UiItem> ui, in HudInput input, HudBlockers blockers)
        {
            for (int i = 0; i < input.Events.Count; i++)
            {
                SimEvent simEvent = input.Events[i];
                _leash.Read(simEvent, input.Floor);
            }

            _leash.Update(input.DeltaSeconds);
            for (int i = 0; i < input.Plan.ViewCount; i++)
            {
                ViewPlan view = input.Plan.View(i);
                _signs.Paint(ui, view, input.Floor, blockers);
                _elevator.Paint(ui, view, input.Floor, blockers);
                _sense.Paint(ui, view, input, blockers);
                _hack.Paint(ui, view, input, blockers);
                _gauges.Paint(ui, view, input, blockers);
                _leash.Paint(ui, view, input.Floor, blockers);
            }
        }

        /// <summary>Hängt eine Fläche an; liegt etwas Wichtiges darunter, bleibt sie durchsichtig.</summary>
        internal static void Add(List<UiItem> ui, HudBlockers blockers, RectF view, UiItem item)
        {
            RectF rect = item.Rect;
            if (rect.Left < view.Left || rect.Right > view.Right || rect.Top < view.Top || rect.Bottom > view.Bottom)
            {
                return;
            }

            if (blockers.IsCovered(rect))
            {
                item.Color = item.Color.Faded(HudStyle.CoveredAlpha);
                item.BackColor = item.BackColor.Faded(HudStyle.CoveredAlpha);
            }

            ui.Add(item);
        }
    }
}
