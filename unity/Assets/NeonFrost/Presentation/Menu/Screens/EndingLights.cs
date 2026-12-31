using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Lässt wenige weiche Lichtpunkte in der Farbe des Endes durch das Bild ziehen, je nach Ende anders.</summary>
    internal sealed class EndingLights
    {
        private const ulong Seed = 21UL;
        private const float SwingPx = 60f;
        private const float WobblePx = 10f;

        private readonly Light[] _lights;
        private readonly SpriteRef _image;
        private readonly LightMotion _motion;
        private readonly Rgba _color;
        private readonly float _speed;

        public EndingLights(ScreenServices services, EndingDef ending)
        {
            MenuTuning tuning = services.Content.Tuning.Menu;
            var random = new Rng(Seed);
            _image = services.Camp.Light;
            _motion = ending.LightMotion;
            _color = ColorOf(ending);
            _speed = tuning.EndingLightPxPerSecond;
            _lights = new Light[tuning.EndingLights];
            for (int i = 0; i < _lights.Length; i++)
            {
                _lights[i] = new Light
                {
                    Start = new Vec2(random.Range(0f, ViewPlan.LogicalWidth), random.Range(0f, ViewPlan.LogicalHeight)),
                    Pace = random.Range(0.6f, 1.4f), Phase = random.Range(0f, MathUtil.TwoPi), Size = random.Range(12f, 26f)
                };
            }
        }

        public static Rgba ColorOf(EndingDef ending)
        {
            return new Rgba(ending.LightColor.R, ending.LightColor.G, ending.LightColor.B);
        }

        public void Paint(List<UiItem> ui, float seconds)
        {
            foreach (Light light in _lights)
            {
                float way = _speed * light.Pace * seconds;
                float sway = MathF.Sin(seconds * 0.5f * light.Pace + light.Phase);
                Vec2 at = light.Start + (_motion == LightMotion.Rise ? new Vec2(sway * WobblePx, -way)
                    : _motion == LightMotion.Fall ? new Vec2(sway * WobblePx, way)
                    : _motion == LightMotion.Swing ? new Vec2(sway * SwingPx, 0f) : new Vec2(way, sway * WobblePx));
                float glow = 0.4f + 0.25f * MathF.Sin(seconds * light.Pace + light.Phase);
                ui.Add(UiItem.Sprite(new RectF(Wrap(at.X, ViewPlan.LogicalWidth - light.Size),
                    Wrap(at.Y, ViewPlan.LogicalHeight - light.Size), light.Size, light.Size), _image, _color.Faded(glow)));
            }
        }

        private static float Wrap(float value, float length)
        {
            return value - MathF.Floor(value / length) * length;
        }

        /// <summary>Hält einen Lichtpunkt.</summary>
        private struct Light
        {
            public Vec2 Start;
            public float Pace;
            public float Phase;
            public float Size;
        }
    }
}
