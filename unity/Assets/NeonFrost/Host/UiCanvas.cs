using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using UnityEngine;
using UnityEngine.UI;

namespace NeonFrost.Host
{
    /// <summary>Baut eine Zeichenfläche in logischen 1280 x 720 über dem Spielbild; Unitys EventSystem ist nicht beteiligt.</summary>
    internal sealed class UiCanvas
    {
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private readonly Canvas _canvas;
        private readonly RectTransform _area;

        /// <param name="order">Höher liegt weiter oben.</param>
        public UiCanvas(Transform parent, string name, int order)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            _canvas = holder.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = order;
            _area = NewRect(_canvas.transform, "Spielbild");
        }

        public Transform Area => _area;

        /// <summary>Lässt die Fläche von dieser Kamera zeichnen; sonst liegt sie unmittelbar auf dem Schirm.</summary>
        public void DrawWith(Camera camera, float distance)
        {
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = camera;
            _canvas.planeDistance = distance;
        }

        public void Fit(in ScreenFrame frame)
        {
            _canvas.scaleFactor = frame.Scale;
            _area.anchoredPosition = new Vector2(frame.OffsetX, -frame.OffsetY) / frame.Scale;
            _area.sizeDelta = new Vector2(ViewPlan.LogicalWidth, ViewPlan.LogicalHeight);
        }

        /// <summary>Rechteck, das von der linken oberen Ecke aus gemessen wird.</summary>
        public static RectTransform NewRect(Transform parent, string name)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)holder.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = TopLeft;
            rect.anchorMax = TopLeft;
            rect.pivot = TopLeft;
            return rect;
        }

        public static Image NewImage(Transform parent, string name, Sprite sprite)
        {
            Image image = NewRect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Text mit Schatten, senkrecht mittig; er bricht nie von selbst um.</summary>
        public static Text NewText(Transform parent, string name, Font font)
        {
            Text text = NewRect(parent, name).gameObject.AddComponent<Text>();
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.75f);
            text.font = font;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>Schrift der Vorlage; fehlt sie, zeigt Unitys eigene wenigstens die Fehlerseite.</summary>
        public static Font LoadFont() => Resources.Load<Font>("Fonts/ui") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static void Place(RectTransform rect, RectF logical)
        {
            rect.anchoredPosition = new Vector2(logical.X, -logical.Y);
            rect.sizeDelta = new Vector2(logical.Width, logical.Height);
        }
    }
}
