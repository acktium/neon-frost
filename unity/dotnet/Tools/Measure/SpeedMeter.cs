using System;
using System.Collections.Generic;
using System.Diagnostics;
using NeonFrost.Core.Api;
using NeonFrost.Core.Run;

namespace NeonFrost.Tools.Measure
{
    /// <summary>Misst die Rechenzeit und den Speichermüll jedes Kernschritts, ohne das Denken des Bots.</summary>
    internal sealed class SpeedMeter : IBotWatcher
    {
        // Die ersten Schritte übersetzt .NET noch; sie sagen nichts über das Spiel.
        private const int WarmUpSteps = 120;

        private long startTicks;
        private long startBytes;
        private int steps;
        private double bytes;

        public Series Milliseconds { get; } = new Series();

        /// <summary>Speichermüll je Schritt in Byte; die Bereinigung davon lässt ein Bild ruckeln.</summary>
        public float BytesPerStep => Milliseconds.Count == 0 ? 0f : (float)(bytes / Milliseconds.Count);

        public void BeforeStep(GameSession session)
        {
            startBytes = GC.GetAllocatedBytesForCurrentThread();
            startTicks = Stopwatch.GetTimestamp();
        }

        public void AfterStep(GameSession session, IReadOnlyList<SimEvent> events)
        {
            long ticks = Stopwatch.GetTimestamp() - startTicks;
            steps++;
            if (steps > WarmUpSteps)
            {
                Milliseconds.Add((float)(ticks * 1000d / Stopwatch.Frequency));
                bytes += GC.GetAllocatedBytesForCurrentThread() - startBytes;
            }
        }
    }
}
