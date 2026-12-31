using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Lässt Flocken, im Rest des Jahres Blüten oder Blätter, über das ganze Bild fallen; unten heraus geht es oben wieder
    /// hinein.
    /// </summary>
    internal sealed class SnowFall
    {
        private const ulong Seed = 9UL;
        private const float SwingPx = 14f;

        // Gewünschte Größen in Pixeln; zwei ist doppelt so häufig.
        private static readonly IReadOnlyList<float> Sizes = new[] { 1f, 2f, 2f, 3f };

        private readonly Flake[] _flakes;
        private readonly float _wind;
        private readonly Rgba _color;

        public SnowFall(MenuTuning tuning, int count, Rgba color) : this(tuning, count, color, tuning.SnowWindFactor)
        {
        }

        /// <param name="wind">Seitliches Tempo als Anteil des Falltempos.</param>
        public SnowFall(MenuTuning tuning, int count, Rgba color, float wind)
        {
            _color = color;
            var random = new Rng(Seed);
            _wind = wind;
            _flakes = new Flake[count];
            for (int i = 0; i < count; i++)
            {
                _flakes[i] = new Flake
                {
                    Start = new Vec2(random.Range(0f, ViewPlan.LogicalWidth), random.Range(0f, ViewPlan.LogicalHeight)),
                    Speed = random.Range(tuning.SnowMinPxPerSecond, tuning.SnowMaxPxPerSecond),
                    Phase = random.Range(0f, MathUtil.TwoPi), Size = random.Pick(Sizes)
                };
            }
        }

        public void Paint(List<UiItem> ui, float seconds)
        {
            foreach (Flake flake in _flakes)
            {
                float x = flake.Start.X + _wind * flake.Speed * seconds + MathF.Sin(seconds * 0.8f + flake.Phase) * SwingPx;
                float y = flake.Start.Y + flake.Speed * seconds;
                byte gray = (byte)(140f + flake.Size * 34f);
                ui.Add(UiItem.Panel(new RectF(Wrap(x, ViewPlan.LogicalWidth - flake.Size), Wrap(y, ViewPlan.LogicalHeight - flake.Size),
                    flake.Size, flake.Size),
                    new Rgba(Part(_color.R, gray), Part(_color.G, gray), Part(_color.B, MathF.Min(255f, gray + 14f)))));
            }
        }

        private static byte Part(byte color, float bright)
        {
            return (byte)(color * bright / 255f);
        }

        private static float Wrap(float value, float length)
        {
            return value - MathF.Floor(value / length) * length;
        }

        /// <summary>Hält eine Flocke.</summary>
        private struct Flake
        {
            public Vec2 Start;
            public float Speed;
            public float Phase;
            public float Size;
        }
    }
}
