using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using UnityEngine;
using UnityEngine.UI;

namespace NeonFrost.Host
{
    /// <summary>Zeichnet HUD und Menüs aus der UiItem-Liste. Ein Platz je Eintrag; die Reihenfolge der Liste bleibt.</summary>
    internal sealed class UiRenderer
    {
        private const int CanvasOrder = 10;

        private readonly List<Slot> _slots = new List<Slot>();
        private readonly SpriteStore _store;
        private readonly Font _font;

        public UiRenderer(Transform parent, SpriteStore store)
        {
            _store = store;
            _font = UiCanvas.LoadFont();
            Canvas = new UiCanvas(parent, "Oberfläche", CanvasOrder);
        }

        public UiCanvas Canvas { get; }

        public void Show(List<UiItem> items, in ScreenFrame frame)
        {
            Canvas.Fit(frame);
            for (int i = 0; i < items.Count; i++)
            {
                if (i == _slots.Count)
                {
                    _slots.Add(new Slot(Canvas.Area, _font));
                }

                _slots[i].Show(items[i], _store);
            }

            for (int i = items.Count; i < _slots.Count; i++)
            {
                _slots[i].Hide();
            }
        }

        /// <summary>Zeigt einen Eintrag: Fläche, Balken (zwei Flächen), Bild oder Text. Unverändertes löst keinen Neuaufbau aus.</summary>
        private sealed class Slot
        {
            private readonly RectTransform _root;
            private readonly Image _back;
            private readonly Image _fill;
            private readonly Text _text;
            private UiItem _shown;
            private bool _isVisible;

            public Slot(Transform parent, Font font)
            {
                _root = UiCanvas.NewRect(parent, "Element");
                _back = UiCanvas.NewImage(_root, "Fläche", null);
                _fill = UiCanvas.NewImage(_root, "Füllung", null);
                _text = UiCanvas.NewText(_root, "Text", font);
            }

            public void Show(in UiItem item, SpriteStore store)
            {
                if (_isVisible && IsSame(_shown, item))
                {
                    return;
                }

                _root.gameObject.SetActive(true);
                _isVisible = true;
                _shown = item;
                var whole = new RectF(0f, 0f, item.Rect.Width, item.Rect.Height);
                UiCanvas.Place(_root, item.Rect);
                _back.enabled = item.Kind != UiKind.Text;
                UiCanvas.Place(_back.rectTransform, whole);
                _back.sprite = item.Kind == UiKind.Sprite ? store.Color(item.Image) : null;
                _back.color = WorldUnits.Tint(item.Kind == UiKind.Bar ? item.BackColor : item.Color);
                ShowFill(item);
                ShowText(item, whole);
            }

            public void Hide()
            {
                if (_isVisible)
                {
                    _isVisible = false;
                    _root.gameObject.SetActive(false);
                }
            }

            private static bool IsSame(in UiItem a, in UiItem b)
            {
                return a.Kind == b.Kind && a.Rect.Equals(b.Rect) && a.Color == b.Color && a.BackColor == b.BackColor
                    && a.Fill == b.Fill && a.FontSize == b.FontSize && a.Align == b.Align && a.Image.Index == b.Image.Index
                    && a.IsBold == b.IsBold && a.Content == b.Content;
            }

            private void ShowFill(in UiItem item)
            {
                _fill.enabled = item.Kind == UiKind.Bar && item.Fill > 0f;
                _fill.color = WorldUnits.Tint(item.Color);
                UiCanvas.Place(_fill.rectTransform, new RectF(0f, 0f, item.Rect.Width * item.Fill, item.Rect.Height));
            }

            private void ShowText(in UiItem item, RectF whole)
            {
                _text.enabled = item.Kind == UiKind.Text;
                if (_text.enabled)
                {
                    _text.text = item.Content ?? "";
                    _text.fontSize = Mathf.Max(1, Mathf.RoundToInt(item.FontSize));
                    _text.fontStyle = item.IsBold ? FontStyle.Bold : FontStyle.Normal;
                    _text.color = WorldUnits.Tint(item.Color);
                    _text.alignment = item.Align == UiAlign.Left ? TextAnchor.MiddleLeft
                        : item.Align == UiAlign.Center ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
                    UiCanvas.Place(_text.rectTransform, whole);
                }
            }
        }
    }
}
