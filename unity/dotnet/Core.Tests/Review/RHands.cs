using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Wiederholbare Zufallseingaben, die den Zustand des Spiels nicht ansehen.</summary>
    internal sealed class RHands
    {
        private const int ButtonCount = 12;
        private readonly Rng rng;
        private readonly PlayerCommand[] current = new PlayerCommand[RunState.BrotherCount];
        private readonly int[] left = new int[RunState.BrotherCount];

        public RHands(ulong seed)
        {
            rng = new Rng(seed, 99UL);
        }

        public TickInput Next()
        {
            return new TickInput(Of(0), Of(1));
        }

        private PlayerCommand Of(int brother)
        {
            PlayerCommand last = current[brother];
            left[brother]--;
            if (left[brother] > 0)
            {
                return new PlayerCommand(last.Move, last.Aim, last.AimIsPoint, last.Held, Buttons.None);
            }

            left[brother] = rng.RangeInt(5, 50);
            Buttons pressed = Buttons.None;
            for (int i = 0; i < ButtonCount; i++)
            {
                pressed |= rng.Chance(0.25f) ? (Buttons)(1 << i) : Buttons.None;
            }

            Vec2 move = Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi));
            current[brother] = new PlayerCommand(move, move, false, pressed, pressed);
            return current[brother];
        }
    }
}
