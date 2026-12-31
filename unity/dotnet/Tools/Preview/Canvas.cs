using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Tools.Preview
{
    /// <summary>
    /// Trägt das entstehende Bild: beleuchtete Farbe, Eigenleuchten und Licht getrennt, damit am Ende
    /// "Farbe mal Licht plus Leuchten" herauskommt wie im Spiel.
    /// </summary>
    internal sealed class Canvas
    {
        public const int Width = (int)ViewPlan.LogicalWidth;
        public const int Height = (int)ViewPlan.LogicalHeight;
        private const int Parts = 3;
        private const float MaxLight = 1.7f;

        private readonly float[] _color = new float[Width * Height * Parts];
        private readonly float[] _glow = new float[Width * Height * Parts];
        private readonly float[] _light = new float[Width * Height * Parts];

        /// <summary>Legt eine Farbe über das Bild; unlit: unabhängig vom Licht.</summary>
        public void Blend(int x, int y, float r, float g, float b, float alpha, bool isUnlit)
        {
            int at = (y * Width + x) * Parts;
            float keep = 1f - alpha;
            float[] target = isUnlit ? _glow : _color;
            for (int i = 0; i < Parts; i++)
            {
                _color[at + i] *= keep;
                _glow[at + i] *= keep;
            }

            target[at] += r * alpha;
            target[at + 1] += g * alpha;
            target[at + 2] += b * alpha;
        }

        /// <summary>Addiert Leuchten.</summary>
        public void Shine(int x, int y, float r, float g, float b)
        {
            int at = (y * Width + x) * Parts;
            _glow[at] += r;
            _glow[at + 1] += g;
            _glow[at + 2] += b;
        }

        /// <summary>Stellt das Umgebungslicht im Rechteck ein.</summary>
        public void Ambient(RectF rect, Rgba color)
        {
            ForEach(rect, (x, y, at) =>
            {
                _light[at] = color.R / 255f;
                _light[at + 1] = color.G / 255f;
                _light[at + 2] = color.B / 255f;
            });
        }

        /// <summary>Addiert ein rundes Licht mit weichem Abfall.</summary>
        public void Light(RectF clip, Vec2 center, float radius, Rgba color, float intensity)
        {
            var box = new RectF(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
            float left = MathF.Max(clip.Left, box.Left);
            float top = MathF.Max(clip.Top, box.Top);
            var part = new RectF(left, top, MathF.Min(clip.Right, box.Right) - left, MathF.Min(clip.Bottom, box.Bottom) - top);
            ForEach(part, (x, y, at) =>
            {
                float away = Vec2.Distance(new Vec2(x, y), center) / radius;
                if (away < 1f)
                {
                    float strength = (1f - away) * (1f - away) * intensity;
                    _light[at] += color.R / 255f * strength;
                    _light[at + 1] += color.G / 255f * strength;
                    _light[at + 2] += color.B / 255f * strength;
                }
            });
        }

        /// <summary>Verrechnet Licht und Leuchten; danach ist alles Farbe, und die Oberfläche kann darübergelegt werden.</summary>
        public void Develop()
        {
            for (int i = 0; i < _color.Length; i++)
            {
                _color[i] = MathF.Min(1f, _color[i] * MathF.Min(MaxLight, _light[i]) + _glow[i]);
                _glow[i] = 0f;
            }
        }

        /// <summary>Rote Randfärbung einer Ansicht.</summary>
        public void Vignette(RectF rect, float strength)
        {
            ForEach(rect, (x, y, at) =>
            {
                float dx = (x - rect.Center.X) / (rect.Width * 0.5f);
                float dy = (y - rect.Center.Y) / (rect.Height * 0.5f);
                float edge = MathUtil.Clamp01((dx * dx + dy * dy - 0.7f) / 1.1f) * strength;
                _color[at] = MathUtil.Lerp(_color[at], 0.7f, edge);
                _color[at + 1] *= 1f - edge;
                _color[at + 2] *= 1f - edge;
            });
        }

        /// <summary>Vollbildblitz und Sättigung.</summary>
        public void Post(PostValues post)
        {
            for (int at = 0; at < _color.Length; at += Parts)
            {
                float gray = _color[at] * 0.3f + _color[at + 1] * 0.59f + _color[at + 2] * 0.11f;
                _color[at] = Mix(_color[at], gray, post.FlashColor.R, post);
                _color[at + 1] = Mix(_color[at + 1], gray, post.FlashColor.G, post);
                _color[at + 2] = Mix(_color[at + 2], gray, post.FlashColor.B, post);
            }
        }

        public PixelImage ToImage()
        {
            var image = new PixelImage(Width, Height);
            for (int i = 0; i < Width * Height; i++)
            {
                for (int k = 0; k < Parts; k++)
                {
                    image.Bytes[i * 4 + k] = (byte)(MathUtil.Clamp01(_color[i * Parts + k]) * 255f + 0.5f);
                }

                image.Bytes[i * 4 + 3] = 255;
            }

            return image;
        }

        private static float Mix(float value, float gray, byte flash, PostValues post)
        {
            return MathUtil.Lerp(MathUtil.Lerp(gray, value, post.Saturation), flash / 255f, post.Flash);
        }

        private static void ForEach(RectF rect, Action<int, int, int> action)
        {
            int left = Math.Max(0, (int)rect.Left);
            int right = Math.Min(Width, (int)MathF.Ceiling(rect.Right));
            int bottom = Math.Min(Height, (int)MathF.Ceiling(rect.Bottom));
            for (int y = Math.Max(0, (int)rect.Top); y < bottom; y++)
            {
                for (int x = left; x < right; x++)
                {
                    action(x, y, (y * Width + x) * Parts);
                }
            }
        }
    }
}
