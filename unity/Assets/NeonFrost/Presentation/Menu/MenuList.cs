using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu
{
    /// <summary>
    /// Führt eine Menüliste: blättern mit Umlauf, Werte ändern, bestätigen, Maus, und zeichnet sie als UiItem-Liste
    /// in ein gegebenes Rechteck. Kennt keine Spielregeln.
    /// </summary>
    public sealed class MenuList
    {
        private const float MarkerWidth = 3f;
        private const float ArrowWidth = 14f;
        private const float ArrowHeight = 16f;
        private const float ArrowSwing = 5f;
        private const float ArrowPace = 3f;

        private readonly IReadOnlyList<MenuEntry> _entries;
        private readonly MenuModelStyle _style;
        private int _selected;
        private int _firstVisible;
        private int _windowStart;
        private int _windowEnd = int.MaxValue;
        private float _seconds;

        /// <summary>selectedId wählt eine Zeile vor (etwa Abbrechen); ohne Angabe die erste freie.</summary>
        public MenuList(IReadOnlyList<MenuEntry> entries, RectF area, MenuModelStyle style, string selectedId = null)
        {
            _entries = entries;
            _style = style;
            Area = area;
            if (selectedId != null)
            {
                Select(selectedId);
            }

            KeepSelectionValid();
        }

        /// <summary>Platz der Liste in logischen 1280 x 720; passt nicht alles hinein, scrollt sie.</summary>
        public RectF Area { get; set; }

        /// <summary>Gewählte Zeile oder null, wenn alle gesperrt sind.</summary>
        public MenuEntry Selected => _selected >= 0 ? _entries[_selected] : null;

        /// <summary>Nummer der gewählten Zeile oder -1.</summary>
        public int SelectedIndex => _selected;

        /// <summary>Falsch, solange die Auswahl anderswo steht (Karten über der Liste); dann ist keine Zeile hervorgehoben.</summary>
        public bool HasFocus { get; set; } = true;

        /// <summary>Zeigt nur die Zeilen von start bis vor end, etwa einen Reiter; geblättert wird trotzdem durch alle.</summary>
        public void ShowOnly(int start, int end)
        {
            _windowStart = start;
            _windowEnd = end;
            ScrollToSelection();
        }

        public void Select(string id)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].Id, id, StringComparison.Ordinal))
                {
                    _selected = i;
                    KeepSelectionValid();
                    return;
                }
            }

            throw new ArgumentException("Das Menü hat keine Zeile mit der Kennung '" + id + "'.", nameof(id));
        }

        /// <summary>Verarbeitet die Eingaben eines Bildes; Zurück geht vor allem anderen.</summary>
        public MenuEvent Update(in MenuInput input)
        {
            KeepSelectionValid();
            if (input.Has(MenuButtons.Back))
            {
                return new MenuEvent(MenuEventKind.Back, null);
            }

            if (input.HasPointer && (input.PointerMoved || input.PointerClicked))
            {
                MenuEvent byPointer = UpdatePointer(input);
                if (byPointer.Kind != MenuEventKind.None)
                {
                    return byPointer;
                }
            }

            if (_selected < 0)
            {
                return default;
            }

            if (input.Has(MenuButtons.Confirm))
            {
                return Confirm();
            }

            int vertical = Direction(input, MenuButtons.Up, MenuButtons.Down);
            if (vertical != 0)
            {
                return SelectIndex(NextEnabled(_selected, vertical));
            }

            int horizontal = Direction(input, MenuButtons.Left, MenuButtons.Right);
            return horizontal != 0 && Selected.Move(horizontal) ? new MenuEvent(MenuEventKind.Changed, Selected) : default;
        }

        /// <summary>Hängt die sichtbaren Zeilen an die Liste an.</summary>
        /// <param name="seconds">Laufende Zeit für die Pfeile der Auswahl.</param>
        public void Paint(List<UiItem> target, float seconds = 0f)
        {
            _seconds = seconds;
            KeepSelectionValid();
            int end = LastVisible();
            for (int i = _firstVisible; i < end; i++)
            {
                PaintRow(target, _entries[i], RowRect(i), HasFocus && i == _selected);
            }
        }

        /// <summary>Rechteck einer Zeile; liegt außerhalb von Area, solange sie weggescrollt ist.</summary>
        public RectF RowRect(int index)
        {
            float top = Area.Top + (index - _firstVisible) * (_style.RowHeight + _style.RowGap);
            return new RectF(Area.X, top, Area.Width, _style.RowHeight);
        }

        private static int Direction(in MenuInput input, MenuButtons negative, MenuButtons positive)
        {
            return (input.Has(positive) ? 1 : 0) - (input.Has(negative) ? 1 : 0);
        }

        private MenuEvent UpdatePointer(in MenuInput input)
        {
            int index = RowAt(input.Pointer);
            if (index < 0)
            {
                return default;
            }

            if (!_entries[index].Enabled)
            {
                return input.PointerClicked ? new MenuEvent(MenuEventKind.Denied, _entries[index]) : default;
            }

            MenuEvent moved = SelectIndex(index);
            if (!input.PointerClicked)
            {
                return moved;
            }

            if (Selected.Kind != MenuEntryKind.Slider)
            {
                return Confirm();
            }

            RectF bar = SliderRect(RowRect(index));
            bool onBar = input.Pointer.X >= bar.Left && input.Pointer.X <= bar.Right;
            bool changed = onBar && Selected.MoveToFraction((input.Pointer.X - bar.Left) / bar.Width);
            return changed ? new MenuEvent(MenuEventKind.Changed, Selected) : moved;
        }

        private MenuEvent Confirm()
        {
            if (!Selected.HasValue)
            {
                return new MenuEvent(MenuEventKind.Activated, Selected);
            }

            bool changed = Selected.Kind != MenuEntryKind.Slider && Selected.Move(1);
            return changed ? new MenuEvent(MenuEventKind.Changed, Selected) : default;
        }

        private MenuEvent SelectIndex(int index)
        {
            if (index == _selected)
            {
                return default;
            }

            _selected = index;
            ScrollToSelection();
            return new MenuEvent(MenuEventKind.Moved, Selected);
        }

        private int RowAt(Vec2 point)
        {
            int end = LastVisible();
            for (int i = _firstVisible; i < end; i++)
            {
                if (RowRect(i).Contains(point))
                {
                    return i;
                }
            }

            return -1;
        }

        // Nächste freie Zeile mit Umlauf; ist keine andere frei, bleibt es bei from.
        private int NextEnabled(int from, int direction)
        {
            int index = from;
            for (int i = 0; i < _entries.Count; i++)
            {
                index = (index + direction + _entries.Count) % _entries.Count;
                if (_entries[index].Enabled)
                {
                    return index;
                }
            }

            return from;
        }

        // Zeilen können sperren, während sie gewählt sind.
        private void KeepSelectionValid()
        {
            if (_selected < 0 || _selected >= _entries.Count || !_entries[_selected].Enabled)
            {
                int start = _selected < 0 ? _entries.Count - 1 : _selected;
                int next = _entries.Count == 0 ? -1 : NextEnabled(start, 1);
                _selected = next >= 0 && _entries[next].Enabled ? next : -1;
            }

            ScrollToSelection();
        }

        private int VisibleRows()
        {
            return Math.Max(1, (int)((Area.Height + _style.RowGap) / (_style.RowHeight + _style.RowGap)));
        }

        private int LastVisible()
        {
            return Math.Min(Math.Min(_entries.Count, _windowEnd), _firstVisible + VisibleRows());
        }

        private void ScrollToSelection()
        {
            int rows = VisibleRows();
            if (_selected >= 0)
            {
                _firstVisible = Math.Max(_selected - rows + 1, Math.Min(_firstVisible, _selected));
            }

            _firstVisible = Math.Max(_windowStart, Math.Min(_firstVisible, Math.Min(_entries.Count, _windowEnd) - rows));
        }

        private RectF SliderRect(RectF row)
        {
            float left = row.Right - _style.Padding - _style.ValueWidth;
            float width = _style.ValueWidth - _style.SliderTextWidth;
            return new RectF(left, row.Center.Y - _style.SliderHeight * 0.5f, width, _style.SliderHeight);
        }

        private void PaintRow(List<UiItem> target, MenuEntry entry, RectF row, bool selected)
        {
            Rgba labelColor = !entry.Enabled ? _style.DisabledLabel : selected ? _style.SelectedLabel : _style.Label;
            target.Add(UiItem.Panel(row, selected ? _style.SelectedRow : _style.Row));
            if (selected)
            {
                PaintSelection(target, row, hasArrows: !entry.HasValue && _style.IsCentered);
            }

            float valueSpace = entry.HasValue ? _style.ValueWidth + _style.Padding : 0f;
            bool isCentered = !entry.HasValue && _style.IsCentered;
            float margin = isCentered ? _style.Padding + ArrowWidth + ArrowSwing : _style.Padding;
            var label = new RectF(row.X + margin, row.Y, row.Width - margin * 2f - valueSpace, row.Height);
            target.Add(TextFit.Line(label, entry.Label, _style.FontSize, labelColor, isCentered ? UiAlign.Center : UiAlign.Left, selected));
            if (entry.HasValue)
            {
                PaintValue(target, entry, row, selected);
            }
        }

        // Leisten an beiden Seiten und zwei Pfeile, die ruhig zur Zeile hin wandern.
        private void PaintSelection(List<UiItem> target, RectF row, bool hasArrows)
        {
            if (_style.Icons != null)
            {
                target.Add(UiItem.Sprite(row, _style.Icons.Band, _style.Marker.Faded(0.22f)));
            }

            target.Add(UiItem.Panel(new RectF(row.X, row.Y, MarkerWidth, row.Height), _style.Marker));
            target.Add(UiItem.Panel(new RectF(row.Right - MarkerWidth, row.Y, MarkerWidth, row.Height), _style.Marker));
            if (hasArrows)
            {
                float swing = MathF.Round(ArrowSwing * (0.5f + 0.5f * MathF.Sin(_seconds * ArrowPace)));
                PaintArrows(target, row.X + _style.Padding + swing, row.Right - _style.Padding - swing, row.Center.Y, pointInwards: true);
            }
        }

        private void PaintArrows(List<UiItem> target, float left, float right, float y, bool pointInwards)
        {
            if (_style.Icons == null)
            {
                return;
            }

            SpriteRef first = pointInwards ? _style.Icons.ArrowRight : _style.Icons.ArrowLeft;
            SpriteRef second = pointInwards ? _style.Icons.ArrowLeft : _style.Icons.ArrowRight;
            target.Add(UiItem.Sprite(new RectF(left, y - ArrowHeight * 0.5f, ArrowWidth, ArrowHeight), first, _style.Marker));
            target.Add(UiItem.Sprite(new RectF(right - ArrowWidth, y - ArrowHeight * 0.5f, ArrowWidth, ArrowHeight), second,
                _style.Marker));
        }

        private void PaintValue(List<UiItem> target, MenuEntry entry, RectF row, bool selected)
        {
            Rgba color = entry.Enabled ? _style.Value : _style.DisabledLabel;
            var value = new RectF(row.Right - _style.Padding - _style.ValueWidth, row.Y, _style.ValueWidth, row.Height);
            if (entry.Kind == MenuEntryKind.Slider)
            {
                target.Add(UiItem.Bar(SliderRect(row), entry.Fraction, color, _style.SliderBack));
                target.Add(TextFit.Line(value, entry.ValueText, _style.FontSize, color, UiAlign.Right, selected));
                return;
            }

            float inner = (ArrowWidth + 6f) * 2f;
            var text = new RectF(value.X + inner * 0.5f, value.Y, value.Width - inner, value.Height);
            target.Add(TextFit.Line(text, entry.ValueText, _style.FontSize, color, UiAlign.Center, selected));
            if (selected)
            {
                PaintArrows(target, value.X, value.Right, value.Center.Y, pointInwards: false);
            }
        }
    }
}
