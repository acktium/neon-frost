using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeigt die deutschen Fehlermeldungen der Inhaltsdateien, wenn das Spiel deshalb nicht starten kann. Der Host benutzt
    /// sie statt GameApp; blättern geht mit hoch und runter.
    /// </summary>
    public sealed class ContentErrorPage
    {
        // Die einzige Überschrift im Code: Ist texts/ selbst kaputt, gibt es keine andere Quelle.
        private const string Heading = "Eine Inhaltsdatei hat einen Fehler. Das Spiel startet, sobald er behoben ist.";
        private const float FontSize = 15f;
        private const int StepLines = 6;

        private static readonly RectF Area = new RectF(60f, 90f, 1160f, 600f);

        private readonly List<string> _lines;
        private int _first;

        public ContentErrorPage(ProblemList problems)
        {
            _lines = TextFit.Wrap(problems.Format().Replace("\r", ""), Area.Width, FontSize);
        }

        /// <summary>Umgebrochene Zeilen aller Meldungen.</summary>
        public int LineCount => _lines.Count;

        private static int VisibleLines => (int)(Area.Height / TextFit.LineHeight(FontSize));

        public void Update(in MenuInput input)
        {
            int step = (input.Has(MenuButtons.Down) ? StepLines : 0) - (input.Has(MenuButtons.Up) ? StepLines : 0);
            _first = Math.Max(0, Math.Min(_first + step, _lines.Count - VisibleLines));
        }

        public void Paint(List<UiItem> ui)
        {
            ui.Add(UiItem.Panel(ScreenArt.Whole, new Rgba(12, 14, 28)));
            ui.Add(TextFit.Line(new RectF(Area.X, 30f, Area.Width, 40f), Heading, HudStyle.BigFont, HudStyle.Amber));
            int end = Math.Min(_lines.Count, _first + VisibleLines);
            float height = TextFit.LineHeight(FontSize);
            for (int i = _first; i < end; i++)
            {
                ui.Add(UiItem.Text(new RectF(Area.X, Area.Y + (i - _first) * height, Area.Width, height), _lines[i], FontSize,
                    HudStyle.Text));
            }
        }
    }
}
