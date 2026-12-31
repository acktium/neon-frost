using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Malt eine züngelnde Flamme aus zwei weichen Lichtflecken: außen orange, innen gelb.</summary>
    internal sealed class FlamePen
    {
        private const float RisePx = 20f;
        private const float InnerShare = 0.55f;

        private static readonly Vec2 TongueSize = new Vec2(20f, 34f);
        private static readonly Rgba Outer = new Rgba(255, 110, 35);
        private static readonly Rgba Inner = new Rgba(255, 215, 120);

        private readonly SpriteRef _soft;

        public FlamePen(SpriteCatalog sprites)
        {
            _soft = sprites.Find("fx/light_radial");
        }

        /// <param name="phase">Zeit in Flammenlängen; jede Flamme steigt einmal je ganzer Zahl auf und vergeht.</param>
        public void Paint(ViewCanvas canvas, Vec2 foot, float phase, float scale, float strength, float sortY)
        {
            float rise = phase - MathF.Floor(phase);
            float visible = strength * (rise < 0.2f ? rise * 5f : 1f - (rise - 0.2f) / 0.8f);
            Vec2 size = TongueSize * (scale * (1.15f - rise * 0.6f));
            var center = foot + new Vec2(MathF.Sin(phase * 5f) * 3f * scale, (-10f - rise * RisePx) * scale);
            canvas.Add(new SpriteDraw(_soft, center, size, SpriteLayer.Standing)
            {
                SortY = sortY, Color = Outer.Faded(visible)
            });
            canvas.Add(new SpriteDraw(_soft, center + new Vec2(0f, size.Y * 0.14f), size * InnerShare, SpriteLayer.Standing)
            {
                SortY = sortY + 0.001f, Color = Inner.Faded(visible)
            });
        }
    }
}
