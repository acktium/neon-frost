using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Run;
using NeonFrost.Core.Tests.Support;

namespace NeonFrost.Core.Tests.Integration
{
    /// <summary>Lässt den Bot echte Ebenen spielen und prüft unterwegs nach jedem Schritt.</summary>
    internal static class BotFights
    {
        /// <summary>Länger braucht der Bot für keine Ebene; danach gilt sie als nicht geschafft.</summary>
        public const int MaxFloorSteps = 15 * 60 * Sim.TickRate;

        public static RunSetup Setup(int floor, ulong seed)
        {
            return new RunSetup(seed, "tank", "runner", startFloor: floor);
        }

        /// <summary>Spielt eine Ebene; endet mit ihr oder nach so vielen Schritten.</summary>
        public static BotRun Play(int floor, ulong seed, int maxSteps, Action<GameSession> afterStep)
        {
            var bot = new BotRun(TestContent.Real, Setup(floor, seed), null, new Watcher(afterStep));
            bot.PlayFloor(maxSteps);
            return bot;
        }

        private sealed class Watcher : IBotWatcher
        {
            private readonly Action<GameSession> afterStep;

            public Watcher(Action<GameSession> afterStep)
            {
                this.afterStep = afterStep;
            }

            public void BeforeStep(GameSession session)
            {
            }

            public void AfterStep(GameSession session, IReadOnlyList<SimEvent> events)
            {
                afterStep(session);
            }
        }
    }
}
