using System.Collections.Generic;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>Beschreibt eine Ansicht der Welt: das ganze Bild oder eine der beiden Hälften.</summary>
    public sealed class ViewPlan
    {
        public const float LogicalWidth = 1280f;
        public const float LogicalHeight = 720f;

        /// <summary>Wert von Brother, wenn die Ansicht beiden gehört.</summary>
        public const int BothBrothers = -1;

        /// <summary>Anteil am 16:9-Spielbild, 0..1, y nach unten. Schwarze Ränder anderer Monitore gehören nicht dazu.</summary>
        public RectF Screen { get; set; } = new RectF(0f, 0f, 1f, 1f);

        /// <summary>Kameramitte in Weltpixeln, ohne Wackeln. Zielen und HUD rechnen nur hiermit.</summary>
        public Vec2 Center { get; set; }

        /// <summary>Zusatzversatz des Bildwackelns in Weltpixeln; nur der Zeichner zählt ihn zur Mitte dazu.</summary>
        public Vec2 ShakeOffset { get; set; }

        /// <summary>Logische Bildpixel je Weltpixel.</summary>
        public float Zoom { get; set; } = 1f;

        /// <summary>0 = erster, 1 = zweiter Bruder, sonst BothBrothers.</summary>
        public int Brother { get; set; } = BothBrothers;

        public Rgba Ambient { get; set; } = Rgba.White;

        /// <summary>Rote Randvignette dieser Ansicht, 0..1; im geteilten Bild sieht sie nur der Verletzte.</summary>
        public float HurtVignette { get; set; }

        /// <summary>Wetterschicht dieser Ansicht.</summary>
        public WeatherLook Weather { get; set; }

        public List<SpriteDraw> Sprites { get; } = new List<SpriteDraw>(1024);
        public List<LightDraw> Lights { get; } = new List<LightDraw>(64);

        /// <summary>Rechteck der Ansicht in logischen 1280 x 720.</summary>
        public RectF LogicalRect => new RectF(
            Screen.X * LogicalWidth, Screen.Y * LogicalHeight, Screen.Width * LogicalWidth, Screen.Height * LogicalHeight);

        /// <summary>Sichtbarer Ausschnitt in Weltpixeln, ohne Wackeln.</summary>
        public RectF VisibleWorld => RectF.FromCenter(
            Center, Screen.Width * LogicalWidth / Zoom, Screen.Height * LogicalHeight / Zoom);

        /// <summary>Rechnet einen Punkt des logischen Bildes in Weltpixel um, auch außerhalb der eigenen Hälfte.</summary>
        public Vec2 LogicalToWorld(Vec2 logical)
        {
            return Center + (logical - LogicalRect.Center) / Zoom;
        }

        public Vec2 WorldToLogical(Vec2 world)
        {
            return LogicalRect.Center + (world - Center) * Zoom;
        }

        /// <summary>Leert die Listen und stellt Vorgaben her, ohne Speicher anzufordern.</summary>
        public void Clear()
        {
            Screen = new RectF(0f, 0f, 1f, 1f);
            Center = Vec2.Zero;
            ShakeOffset = Vec2.Zero;
            Zoom = 1f;
            Brother = BothBrothers;
            Ambient = Rgba.White;
            HurtVignette = 0f;
            Weather = default;
            Sprites.Clear();
            Lights.Clear();
        }
    }
}
