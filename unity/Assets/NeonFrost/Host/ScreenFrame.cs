using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Host
{
    /// <summary>Beschreibt, wo das 16:9-Spielbild im Fenster liegt; andere Monitore bekommen schwarze Ränder.</summary>
    internal readonly struct ScreenFrame
    {
        /// <summary>Linker und oberer Rand in Bildschirmpixeln.</summary>
        public readonly float OffsetX;
        public readonly float OffsetY;

        /// <summary>Bildschirmpixel je logischem Pixel (1280 x 720).</summary>
        public readonly float Scale;

        private readonly float _screenWidth;
        private readonly float _screenHeight;

        /// <summary>Legt das Spielbild so groß wie möglich mittig in das Fenster; ein verkleinertes Fenster meldet 0.</summary>
        public ScreenFrame(int screenWidth, int screenHeight)
        {
            _screenWidth = MathF.Max(1f, screenWidth);
            _screenHeight = MathF.Max(1f, screenHeight);
            Scale = MathF.Min(_screenWidth / ViewPlan.LogicalWidth, _screenHeight / ViewPlan.LogicalHeight);
            OffsetX = (_screenWidth - ViewPlan.LogicalWidth * Scale) * 0.5f;
            OffsetY = (_screenHeight - ViewPlan.LogicalHeight * Scale) * 0.5f;
        }

        /// <summary>Falsch, wenn Ränder schwarz gefüllt werden müssen.</summary>
        public bool FillsScreen => OffsetX < 0.5f && OffsetY < 0.5f;

        /// <summary>Punkt im Fenster (y nach unten) in logische 1280 x 720.</summary>
        public Vec2 ToLogical(Vec2 screen) => new Vec2((screen.X - OffsetX) / Scale, (screen.Y - OffsetY) / Scale);

        /// <summary>Anteil am Spielbild (y nach unten) als Anteil am Fenster mit y nach oben, wie Camera.rect ihn will.</summary>
        public RectF ToViewport(RectF share)
        {
            float width = ViewPlan.LogicalWidth * Scale / _screenWidth;
            float height = ViewPlan.LogicalHeight * Scale / _screenHeight;
            return new RectF(OffsetX / _screenWidth + share.X * width, 1f - OffsetY / _screenHeight - share.Bottom * height,
                share.Width * width, share.Height * height);
        }
    }
}
