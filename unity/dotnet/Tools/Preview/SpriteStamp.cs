using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Tools.Preview
{
    /// <summary>Stempelt ein Bild gedreht, gespiegelt und getönt auf die Leinwand; Zwischenpunkte werden weich gemischt.</summary>
    internal sealed class SpriteStamp
    {
        private readonly Canvas _canvas;
        private readonly float[] _sample = new float[4];

        public SpriteStamp(Canvas canvas)
        {
            _canvas = canvas;
        }

        /// <summary>Nennt, wie die Farbe eines Bildes auf die Leinwand kommt.</summary>
        public enum Mode
        {
            Lit,
            Unlit,
            Additive,

            /// <summary>Nur die Umrissfläche in Weiß (Trefferblitz).</summary>
            Silhouette
        }

        /// <param name="at">Ort des Ankerpunkts im Bild 1280 x 720.</param>
        /// <param name="size">Gezeichnete Größe in Bildpunkten.</param>
        /// <param name="anchor">Ankerpunkt als Anteil 0..1 der Bildgröße.</param>
        public void Draw(PixelImage image, RectF clip, Vec2 at, Vec2 size, Vec2 anchor, float rotation, SpriteFlip flip,
            Rgba tint, float strength, Mode mode)
        {
            float cos = MathF.Cos(rotation);
            float sin = MathF.Sin(rotation);
            float reach = new Vec2(MathF.Max(anchor.X, 1f - anchor.X) * size.X, MathF.Max(anchor.Y, 1f - anchor.Y) * size.Y).Length + 1f;
            int left = (int)MathF.Max(clip.Left, at.X - reach);
            int top = (int)MathF.Max(clip.Top, at.Y - reach);
            int right = (int)MathF.Min(clip.Right, at.X + reach + 1f);
            int bottom = (int)MathF.Min(clip.Bottom, at.Y + reach + 1f);
            for (int y = top; y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    float dx = x + 0.5f - at.X;
                    float dy = y + 0.5f - at.Y;
                    float localX = dx * cos + dy * sin;
                    float localY = dy * cos - dx * sin;
                    localX = (flip & SpriteFlip.Horizontal) != 0 ? -localX : localX;
                    localY = (flip & SpriteFlip.Vertical) != 0 ? -localY : localY;
                    float u = localX / size.X + anchor.X;
                    float v = localY / size.Y + anchor.Y;
                    if (u >= 0f && v >= 0f && u < 1f && v < 1f)
                    {
                        Sample(image, u * image.Width - 0.5f, v * image.Height - 0.5f);
                        Put(x, y, tint, strength, mode);
                    }
                }
            }
        }

        private void Put(int x, int y, Rgba tint, float strength, Mode mode)
        {
            float alpha = _sample[3] * tint.A / 255f * strength;
            if (alpha <= 0.003f)
            {
                return;
            }

            float r = _sample[0] * tint.R / 255f;
            float g = _sample[1] * tint.G / 255f;
            float b = _sample[2] * tint.B / 255f;
            switch (mode)
            {
                case Mode.Additive:
                    _canvas.Shine(x, y, r * alpha, g * alpha, b * alpha);
                    break;
                case Mode.Silhouette:
                    _canvas.Blend(x, y, 1f, 1f, 1f, alpha, true);
                    break;
                default:
                    _canvas.Blend(x, y, r, g, b, alpha, mode == Mode.Unlit);
                    break;
            }
        }

        private void Sample(PixelImage image, float x, float y)
        {
            int left = (int)MathF.Floor(x);
            int top = (int)MathF.Floor(y);
            float fx = x - left;
            float fy = y - top;
            Array.Clear(_sample, 0, _sample.Length);
            Gather(image, left, top, (1f - fx) * (1f - fy));
            Gather(image, left + 1, top, fx * (1f - fy));
            Gather(image, left, top + 1, (1f - fx) * fy);
            Gather(image, left + 1, top + 1, fx * fy);
            if (_sample[3] > 0f)
            {
                _sample[0] /= _sample[3];
                _sample[1] /= _sample[3];
                _sample[2] /= _sample[3];
            }
        }

        private void Gather(PixelImage image, int x, int y, float weight)
        {
            int at = (MathUtil.Clamp(y, 0, image.Height - 1) * image.Width + MathUtil.Clamp(x, 0, image.Width - 1)) * 4;
            float alpha = image.Bytes[at + 3] / 255f * weight;
            _sample[0] += image.Bytes[at] / 255f * alpha;
            _sample[1] += image.Bytes[at + 1] / 255f * alpha;
            _sample[2] += image.Bytes[at + 2] / 255f * alpha;
            _sample[3] += alpha;
        }
    }
}
