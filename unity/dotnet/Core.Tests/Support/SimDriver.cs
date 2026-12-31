using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Tests.Support
{
    /// <summary>Treibt eine echte GameSession über viele Schritte mit zufälligen, aber wiederholbaren Eingaben.</summary>
    internal sealed class SimDriver
    {
        // So viele Schritte behält ein Bruder eine Entscheidung bei; kürzer zappelte er nur auf der Stelle.
        private const int MinHoldTicks = 10;
        private const int MaxHoldTicks = 60;

        private readonly Rng rng;
        private readonly PlayerCommand[] current = new PlayerCommand[RunState.BrotherCount];
        private readonly int[] holdLeft = new int[RunState.BrotherCount];

        public SimDriver(ContentDb content, RunSetup setup, ulong inputSeed)
        {
            Session = GameSession.StartRun(content, setup);
            rng = new Rng(inputSeed);
        }

        public GameSession Session { get; }

        /// <param name="afterStep">Prüfung nach jedem Schritt.</param>
        public SimDriver Run(int steps, Action<GameSession> afterStep = null)
        {
            for (int i = 0; i < steps; i++)
            {
                Session.Step(new TickInput(Next(0), Next(1)));
                afterStep?.Invoke(Session);
            }

            return this;
        }

        private PlayerCommand Next(int brother)
        {
            holdLeft[brother]--;
            if (holdLeft[brother] > 0)
            {
                current[brother] = Inputs.WithoutPresses(current[brother]);
                return current[brother];
            }

            holdLeft[brother] = rng.RangeInt(MinHoldTicks, MaxHoldTicks);
            Vec2 move = rng.Chance(0.85f) ? Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi)) : Vec2.Zero;
            Vec2 aim = rng.Chance(0.5f) ? Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi)) : Vec2.Zero;
            Buttons pressed = Buttons.None;
            foreach (Buttons button in new[] { Buttons.Fire, Buttons.Melee, Buttons.Dodge, Buttons.Interact, Buttons.SwitchGun })
            {
                pressed |= rng.Chance(0.4f) ? button : Buttons.None;
            }

            current[brother] = new PlayerCommand(move, aim, false, pressed, pressed);
            return current[brother];
        }
    }
}
