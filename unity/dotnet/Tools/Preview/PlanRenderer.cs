using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Tools.Preview
{
    /// <summary>
    /// Zeichnet einen fertigen Bildplan mit den echten Bildern, so wie der Host es tun soll: Schichten in Listenreihenfolge,
    /// Licht, Leuchtebenen, Wetter, Trennlinie, Oberfläche. Ohne Bloom; kein Farburteil, sondern eine Kontrolle.
    /// </summary>
    internal sealed class PlanRenderer
    {
        private const int FlakesAtFullStrength = 420;
        private const float DividerPx = 3f;

        private readonly SpriteCatalog _catalog;
        private readonly PictureStore _pictures;
        private readonly Canvas _canvas = new Canvas();
        private readonly SpriteStamp _stamp;

        public PlanRenderer(SpriteCatalog catalog, PictureStore pictures)
        {
            _catalog = catalog;
            _pictures = pictures;
            _stamp = new SpriteStamp(_canvas);
        }

        public PixelImage Render(FramePlan plan)
        {
            for (int i = 0; i < plan.ViewCount; i++)
            {
                ViewPlan view = plan.View(i);
                RectF clip = view.LogicalRect;
                _canvas.Ambient(clip, view.Ambient);
                foreach (LightDraw light in view.Lights)
                {
                    _canvas.Light(clip, ToScreen(view, light.Position), light.Radius * view.Zoom, light.Color, light.Intensity);
                }

                foreach (SpriteDraw draw in view.Sprites)
                {
                    DrawSprite(view, clip, draw);
                }
            }

            _canvas.Develop();
            for (int i = 0; i < plan.ViewCount; i++)
            {
                DrawWeather(plan.View(i));
                _canvas.Vignette(plan.View(i).LogicalRect, plan.View(i).HurtVignette);
            }

            _canvas.Post(plan.Post);
            DrawDivider(plan);
            foreach (UiItem item in plan.Ui)
            {
                DrawUi(item);
            }

            return _canvas.ToImage();
        }

        private static Vec2 ToScreen(ViewPlan view, Vec2 world)
        {
            return view.WorldToLogical(world - view.ShakeOffset);
        }

        private static bool IsUnlit(SpriteLayer layer)
        {
            return layer == SpriteLayer.GroundMark || layer >= SpriteLayer.Overhead;
        }

        private void DrawSprite(ViewPlan view, RectF clip, in SpriteDraw draw)
        {
            Vec2 at = ToScreen(view, draw.Position);
            Vec2 size = draw.Size * view.Zoom;
            PixelImage image = _pictures.Color(draw.Sprite);
            if (image == null)
            {
                Fill(RectF.FromCenter(at, size.X, size.Y), new Rgba(255, 0, 200));
                return;
            }

            Vec2 own = _catalog.SizeOf(draw.Sprite);
            Vec2 anchor = _catalog.AnchorOf(draw.Sprite);
            var share = new Vec2(anchor.X / own.X, anchor.Y / own.Y);
            SpriteStamp.Mode mode = _catalog.IsAdditive(draw.Sprite) ? SpriteStamp.Mode.Additive
                : IsUnlit(draw.Layer) ? SpriteStamp.Mode.Unlit : SpriteStamp.Mode.Lit;
            _stamp.Draw(image, clip, at, size, share, draw.Rotation, draw.Flip, draw.Color, 1f, mode);
            if (draw.HitFlash > 0f)
            {
                _stamp.Draw(image, clip, at, size, share, draw.Rotation, draw.Flip, Rgba.White, draw.HitFlash,
                    SpriteStamp.Mode.Silhouette);
            }

            PixelImage glow = draw.Glow > 0f ? _pictures.Glow(draw.Sprite) : null;
            if (glow != null)
            {
                _stamp.Draw(glow, clip, at, size, share, draw.Rotation, draw.Flip, draw.Color, draw.Glow, SpriteStamp.Mode.Additive);
            }
        }

        // Feste Flocken aus einem eigenen Zufallsstrom: nur ein Eindruck von Dichte und Windrichtung.
        private void DrawWeather(ViewPlan view)
        {
            WeatherLook look = view.Weather;
            RectF rect = view.LogicalRect;
            var random = new Rng(11UL, (ulong)(view.Brother + 2));
            bool isRain = look.Kind == WeatherKind.Rain;
            if (look.Kind == WeatherKind.None || look.Kind == WeatherKind.Fog)
            {
                Fill(rect, new Rgba(190, 200, 215).Faded(look.Strength * 0.2f));
                return;
            }

            float share = rect.Width * rect.Height / (ViewPlan.LogicalWidth * ViewPlan.LogicalHeight);
            for (int i = 0; i < (int)(FlakesAtFullStrength * look.Strength * share); i++)
            {
                var at = new Vec2(random.Range(rect.Left, rect.Right), random.Range(rect.Top, rect.Bottom));
                float size = isRain ? 1f : random.Range(1.5f, 3.5f);
                Fill(new RectF(at.X, at.Y, size, isRain ? 11f : size), new Rgba(225, 235, 250).Faded(random.Range(0.3f, 0.75f)));
            }
        }

        private void DrawDivider(FramePlan plan)
        {
            DividerLine line = plan.Divider;
            if (line.Growth <= 0f)
            {
                return;
            }

            float from = line.Origin * (1f - line.Growth);
            float length = line.Growth;
            RectF bar = line.Vertical
                ? new RectF(ViewPlan.LogicalWidth * 0.5f - DividerPx * 0.5f, from * ViewPlan.LogicalHeight, DividerPx,
                    length * ViewPlan.LogicalHeight)
                : new RectF(from * ViewPlan.LogicalWidth, ViewPlan.LogicalHeight * 0.5f - DividerPx * 0.5f,
                    length * ViewPlan.LogicalWidth, DividerPx);
            Fill(bar, new Rgba(12, 14, 26));
        }

        private void DrawUi(in UiItem item)
        {
            switch (item.Kind)
            {
                case UiKind.Panel:
                    Fill(item.Rect, item.Color);
                    break;
                case UiKind.Bar:
                    Fill(item.Rect, item.BackColor);
                    Fill(new RectF(item.Rect.X, item.Rect.Y, item.Rect.Width * item.Fill, item.Rect.Height), item.Color);
                    break;
                case UiKind.Sprite:
                    PixelImage image = item.Image.Exists ? _pictures.Color(item.Image) : null;
                    if (image == null)
                    {
                        Fill(item.Rect, new Rgba(255, 0, 200));
                        break;
                    }

                    _stamp.Draw(image, new RectF(0f, 0f, Canvas.Width, Canvas.Height), item.Rect.Center, item.Rect.Size,
                        new Vec2(0.5f, 0.5f), 0f, SpriteFlip.None, item.Color, 1f, SpriteStamp.Mode.Lit);
                    break;
                default:
                    DrawText(item);
                    break;
            }
        }

        private void DrawText(in UiItem item)
        {
            string text = item.Content ?? "";
            float dot = item.FontSize / 10f;
            float step = (TinyFont.Columns + 1) * dot;
            float width = text.Length * step;
            float left = item.Align == UiAlign.Left ? item.Rect.Left
                : item.Align == UiAlign.Center ? item.Rect.Center.X - width * 0.5f : item.Rect.Right - width;
            float top = item.Rect.Center.Y - TinyFont.Rows * dot * 0.5f;
            for (int y = (int)top; y < top + TinyFont.Rows * dot; y++)
            {
                for (int x = (int)left; x < left + width; x++)
                {
                    int column = (int)((x + 0.5f - left) / dot);
                    int row = (int)((y + 0.5f - top) / dot);
                    int sign = column / (TinyFont.Columns + 1);
                    column %= TinyFont.Columns + 1;
                    if (x >= left - 0.5f && y >= top - 0.5f && sign < text.Length && column < TinyFont.Columns
                        && row < TinyFont.Rows && TinyFont.IsSet(text[sign], column, row))
                    {
                        Put(x, y, item.Color);
                    }
                }
            }
        }

        private void Fill(RectF rect, Rgba color)
        {
            for (int y = Math.Max(0, (int)rect.Top); y < Math.Min(Canvas.Height, rect.Bottom); y++)
            {
                for (int x = Math.Max(0, (int)rect.Left); x < Math.Min(Canvas.Width, rect.Right); x++)
                {
                    Put(x, y, color);
                }
            }
        }

        private void Put(int x, int y, Rgba color)
        {
            if (x >= 0 && y >= 0 && x < Canvas.Width && y < Canvas.Height)
            {
                _canvas.Blend(x, y, color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f, false);
            }
        }
    }
}
