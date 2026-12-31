using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Zeigt, wer in einem Versteck steckt: ein Ring in Bruderfarbe davor und zwei Augen im Spalt. Rote Augen heißen, dass
    /// jemand davon weiß; ein Kreis darüber läuft voll, solange einer das Versteck aufreißt.
    /// </summary>
    internal sealed class HideoutPainter
    {
        // Augen im oberen Viertel des Bilds; sie blinzeln ab und zu.
        private const float EyesHeightShare = 0.74f;
        private const float EyeGapPx = 4f;
        private const float EyePx = 4f;
        private const float BlinkEverySeconds = 3.4f;
        private const float BlinkSeconds = 0.14f;

        private const float RingFlatten = 0.43f;
        private const float RingExtraPx = 14f;
        private const float RingAlpha = 0.75f;
        private const float OpenRadiusPx = 11f;
        private const float OpenWidthPx = 3f;
        private const float OpenAbovePx = 18f;

        private static readonly Rgba Known = new Rgba(255, 70, 60);
        private static readonly Rgba OpenBack = new Rgba(20, 20, 32, 170);

        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef _ring;
        private readonly SpriteRef _dot;
        private readonly ShapePen _pen;
        private readonly HideoutTuning _tuning;

        public HideoutPainter(HideoutTuning tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _sprites = sprites;
            _ring = sprites.Find("fx/ring");
            _dot = sprites.Find("fx/spark_3");
            _pen = new ShapePen(sprites) { Layer = SpriteLayer.Overhead };
        }

        public void Paint(PaintScene scene, Player player)
        {
            Prop prop = scene.Floor.FindProp(player.Hideout.PropId);
            if (prop == null)
            {
                return;
            }

            HideoutState hideout = player.Hideout;
            Rgba own = BrotherColors.Of(player.Brother);
            float height = _sprites.SizeOf(_sprites.Find(prop.Def.Sprites[0])).Y;
            Vec2 foot = prop.Pos + new Vec2(0f, PropPainter.BaseBelowCenterPx);
            float width = prop.Body.Width + RingExtraPx;
            scene.Canvas.Add(new SpriteDraw(_ring, foot, new Vec2(width, width * RingFlatten), SpriteLayer.GroundMark)
            {
                Color = own.Faded(RingAlpha)
            });

            if (scene.Time % BlinkEverySeconds < BlinkEverySeconds - BlinkSeconds)
            {
                PaintEyes(scene, foot, height, hideout.KnownLeft > 0f ? Known : Rgba.Lerp(own, Known, hideout.Discovery));
            }

            if (hideout.OpenSeconds > 0f)
            {
                const float Top = -MathF.PI / 2f;
                Vec2 at = foot - new Vec2(0f, height + OpenAbovePx);
                _pen.Circle(scene.Canvas, at, OpenRadiusPx, OpenWidthPx, OpenBack);
                _pen.Arc(scene.Canvas, at, OpenRadiusPx, Top,
                    Top + MathUtil.TwoPi * MathUtil.Clamp01(hideout.OpenSeconds / _tuning.OpenSeconds), OpenWidthPx, Known);
            }
        }

        private void PaintEyes(PaintScene scene, Vec2 foot, float height, Rgba color)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vec2 at = foot + new Vec2(side * EyeGapPx, -height * EyesHeightShare);
                scene.Canvas.Add(new SpriteDraw(_dot, at, new Vec2(EyePx, EyePx), SpriteLayer.Overhead) { Color = color, Glow = 1f });
            }
        }
    }
}
