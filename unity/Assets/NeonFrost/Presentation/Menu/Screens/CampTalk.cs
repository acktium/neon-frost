using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeigt das Gespräch am Feuer als Sprechblase über dem, der redet. Wer das ist, steht in dialogs.json vor dem Doppelpunkt;
    /// eine Zeile ohne Namen erzählt niemand und schwebt über dem Feuer. Wer nicht mitspielt, ist nur als Stimme dabei: ohne Zipfel.
    /// </summary>
    internal sealed class CampTalk
    {
        private const float FontSize = 21f;
        private const float LineHeight = 28f;
        private const float TextWidth = 400f;

        // Weiter rechts verdeckte die Blase den Stern auf dem Baum.
        private const float RightEnd = 934f;
        private const float Bottom = CampScene.GroundTop;
        private const int Nobody = -1;

        // So viele Buchstaben liegen zwischen zwei Sprechlauten.
        private const int LettersPerBlip = 4;

        private readonly ScreenServices _services;
        private readonly CampScene _scene;
        private readonly Dialogue _dialogue;
        private readonly Line[] _lines;
        private int _blips;

        public CampTalk(ScreenServices services, CampScene scene, IReadOnlyList<string> lines, MenuTuning tuning)
        {
            _services = services;
            _scene = scene;
            _lines = new Line[lines.Count];
            var spoken = new string[lines.Count];
            for (int i = 0; i < lines.Count; i++)
            {
                int speaker = SpeakerOf(lines[i], out spoken[i]);
                _lines[i] = new Line(speaker, TextFit.Wrap(spoken[i], TextWidth, FontSize));
            }

            _dialogue = new Dialogue(spoken, tuning);
        }

        public bool IsDone => _dialogue.IsDone;

        public void Update(in MenuInput input, float deltaSeconds)
        {
            int line = _dialogue.Index;
            _dialogue.Update(input, deltaSeconds);
            int blips = _dialogue.IsDone ? 0 : _dialogue.Letters / LettersPerBlip;
            if (blips != _blips && line == _dialogue.Index)
            {
                _services.Sounds.Add("speech_blip");
            }

            _blips = blips;
        }

        public void Paint(List<UiItem> ui)
        {
            Line line = _lines[_dialogue.Index];
            Rgba color = line.Speaker == Nobody ? HudStyle.Dim : HudStyle.OfBrother(line.Speaker);
            bool isHere = line.Speaker != Nobody && _scene.IsHere(line.Speaker);
            float mouth = line.Speaker == Nobody ? ViewPlan.LogicalWidth * 0.5f : CampScene.PlaceOf(line.Speaker);
            float height = 44f + line.Wrapped.Count * LineHeight;
            float left = MathF.Min(mouth - line.Width * 0.5f, RightEnd - line.Width);
            var box = new RectF(left, Bottom - height, line.Width, height);
            PaintBox(ui, box, color);
            if (isHere)
            {
                ui.Add(UiItem.Sprite(new RectF(mouth - 9.5f, box.Bottom - 1f, 19f, 15f), _services.Camp.BubbleTail, color));
            }

            if (line.Speaker != Nobody)
            {
                ui.Add(UiItem.Text(new RectF(box.X + 16f, box.Y + 6f, 160f, 22f), _services.Texts.Get(HudStyle.NameKey(line.Speaker)),
                    HudStyle.NormalFont, color));
            }

            for (int i = 0; i < _lines.Length; i++)
            {
                bool isCurrent = i == _dialogue.Index;
                float x = box.Right - 16f - (_lines.Length - 1 - i) * 14f;
                ui.Add(UiItem.Panel(RectF.FromCenter(new Vec2(x, box.Y + 16f), isCurrent ? 8f : 5f, isCurrent ? 8f : 5f),
                    isCurrent ? color : new Rgba(90, 100, 130)));
            }

            line.Type(_dialogue.Letters);
            for (int i = 0; i < line.Shown.Length; i++)
            {
                ui.Add(UiItem.Text(new RectF(box.X + 16f, box.Y + 32f + i * LineHeight, box.Width - 24f, LineHeight), line.Shown[i],
                    FontSize, HudStyle.Text));
            }
        }

        private static void PaintBox(List<UiItem> ui, RectF box, Rgba color)
        {
            ui.Add(UiItem.Panel(box, color.Faded(0.7f)));
            ui.Add(UiItem.Panel(box.Inflate(-1f), new Rgba(12, 14, 26)));
            ui.Add(UiItem.Panel(new RectF(box.X, box.Y + 6f, 4f, box.Height - 12f), color));
        }

        private int SpeakerOf(string line, out string spoken)
        {
            for (int i = 0; i < DeviceSeats.BrotherCount; i++)
            {
                string name = _services.Texts.Get(HudStyle.NameKey(i)) + ": ";
                if (line.StartsWith(name, StringComparison.Ordinal))
                {
                    spoken = line.Substring(name.Length);
                    return i;
                }
            }

            spoken = line;
            return Nobody;
        }

        /// <summary>Hält eine Zeile des Gesprächs, umgebrochen und so weit getippt, wie sie gerade zu sehen ist.</summary>
        private sealed class Line
        {
            public readonly int Speaker;
            public readonly float Width;
            public readonly IReadOnlyList<string> Wrapped;
            public readonly string[] Shown;

            public Line(int speaker, IReadOnlyList<string> wrapped)
            {
                Speaker = speaker;
                Wrapped = wrapped;
                Shown = new string[wrapped.Count];
                float widest = 120f;
                foreach (string line in wrapped)
                {
                    widest = MathF.Max(widest, TextFit.Width(line, FontSize));
                }

                Width = widest + 34f;
            }

            /// <summary>Zeigt die ersten letters Zeichen; ein neuer Text entsteht nur, wenn ein Buchstabe dazukommt.</summary>
            public void Type(int letters)
            {
                for (int i = 0; i < Shown.Length; i++)
                {
                    int count = Math.Max(0, Math.Min(letters, Wrapped[i].Length));
                    if (Shown[i] == null || Shown[i].Length != count)
                    {
                        Shown[i] = Wrapped[i].Substring(0, count);
                    }

                    // Das Leerzeichen, an dem umgebrochen wurde, zählt mit.
                    letters -= Wrapped[i].Length + 1;
                }
            }
        }
    }
}
