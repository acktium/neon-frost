using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Schreibt die Zustände eines Bruders als kurze Wörter mit Restsekunden: höchstens drei und nur so viele, wie ganz
    /// hineinpassen; der Rest steht als Zahl da.</summary>
    public sealed class StatusLine
    {
        private const int MaxShown = 3;
        private const float Gap = 8f;

        // Erst wenn es wirklich hilft, steht es da.
        private const float DarkFrom = 0.5f;

        private readonly UiTexts _texts;
        private readonly List<string> _found = new List<string>();
        private readonly List<Rgba> _colors = new List<Rgba>();

        public StatusLine(UiTexts texts)
        {
            _texts = texts;
        }

        /// <summary>Schreibt rechtsbündig in area; Wichtiges (kann nicht handeln) steht zuerst.</summary>
        public void Paint(List<UiItem> ui, RectF area, Player player)
        {
            Collect(player);
            float right = area.Right;
            int shown = CountFitting(area.Width);
            if (_found.Count > shown)
            {
                right = Write(ui, area, right, _texts.Fill("hud.more", _found.Count - shown), HudStyle.Dim);
            }

            for (int i = shown - 1; i >= 0; i--)
            {
                right = Write(ui, area, right, _found[i], _colors[i]);
            }
        }

        // Mindestens der wichtigste Zustand steht immer da.
        private int CountFitting(float width)
        {
            float used = 0f;
            int shown = 0;
            for (int i = 0; i < _found.Count && i < MaxShown; i++)
            {
                used += TextFit.Width(_found[i], TextFit.MinFontSize) + Gap;
                bool isLast = i == _found.Count - 1;
                float more = isLast ? 0f : TextFit.Width(_texts.Fill("hud.more", _found.Count - i - 1), TextFit.MinFontSize) + Gap;
                if (i > 0 && used + more - Gap > width)
                {
                    break;
                }

                shown = i + 1;
            }

            return shown;
        }

        private static float Write(List<UiItem> ui, RectF area, float right, string text, Rgba color)
        {
            float width = TextFit.Width(text, TextFit.MinFontSize);
            float left = right - width < area.X ? area.X : right - width;
            if (right - left > 8f)
            {
                ui.Add(UiItem.Text(new RectF(left, area.Y, right - left, area.Height), text, TextFit.MinFontSize, color, UiAlign.Right));
            }

            return left - Gap;
        }

        private void Collect(Player player)
        {
            _found.Clear();
            _colors.Clear();
            StatusState status = player.Status;
            AddHideout(player);
            Add(status.Left(StatusKind.Frozen), "hud.frozen", HudStyle.Cyan);
            Add(status.Left(StatusKind.Stunned), "hud.stunned", HudStyle.Warn);
            Add(status.Left(StatusKind.Asleep), "hud.asleep", HudStyle.Dim);
            Add(status.Left(StatusKind.Burning), "hud.burning", HudStyle.Danger);
            Add(MathF.Max(player.Weapons.JamLeft, player.Ability.JamLeft), "hud.jammed", HudStyle.Danger);
            Add(status.Left(StatusKind.Chilled), "hud.chilled", HudStyle.Cyan);
            Add(status.Left(StatusKind.Slowed), "hud.slowed", HudStyle.Dim);
            Add(player.Ability.IsCloaked ? player.Ability.ActiveLeft : 0f, "hud.cloaked", HudStyle.Good);
            Add(player.Inventory.StimLeft, "hud.stim", HudStyle.Good);
            Add(player.Inventory.WineLeft, "hud.wine", HudStyle.Amber);
        }

        // Erst das Versteck: Ob jemand davon weiß, ist dort das Wichtigste.
        private void AddHideout(Player player)
        {
            HideoutState hideout = player.Hideout;
            if (hideout.OpenSeconds > 0f)
            {
                AddWord("hud.hideout_opening", HudStyle.Danger);
            }
            else if (hideout.KnownLeft > 0f)
            {
                Add(hideout.KnownLeft, "hud.hideout_known", HudStyle.Danger);
            }
            else if (player.IsHidden)
            {
                AddWord("hud.hidden", HudStyle.Good);
            }
            else if (player.Motion.Darkness > DarkFrom)
            {
                AddWord("hud.in_dark", HudStyle.Good);
            }
        }

        private void AddWord(string key, Rgba color)
        {
            _found.Add(_texts.Get(key));
            _colors.Add(color);
        }

        private void Add(float seconds, string key, Rgba color)
        {
            if (seconds > 0f)
            {
                _found.Add(_texts.Fill("hud.status", "name", _texts.Get(key), "n", _texts.Number((int)MathF.Ceiling(seconds))));
                _colors.Add(color);
            }
        }
    }
}
