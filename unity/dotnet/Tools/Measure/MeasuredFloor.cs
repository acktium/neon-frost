using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Run;
using NeonFrost.Tools.Commands;

namespace NeonFrost.Tools.Measure
{
    /// <summary>Hält eine vom Bot gespielte Ebene zusammen mit dem Messgerät, das ihm zusah.</summary>
    internal sealed class MeasuredFloor<TMeter> where TMeter : class, IBotWatcher
    {
        private MeasuredFloor(BotFloorResult result, TMeter meter)
        {
            Result = result;
            Meter = meter;
        }

        public BotFloorResult Result { get; }
        public TMeter Meter { get; }

        /// <param name="build">Feste Ausrüstung oder null.</param>
        /// <param name="isParallel">Für Zeitmessungen falsch: Nebeneinander gerechnet bremsen sich die Läufe.</param>
        public static IEnumerable<MeasuredFloor<TMeter>> Play(ContentDb content, BotOptions options, BotBuild build,
            Func<TMeter> newMeter, bool isParallel)
        {
            IEnumerable<RunSetup> setups = BotPlay.Setups(content, options);
            Func<RunSetup, MeasuredFloor<TMeter>> play = setup =>
            {
                TMeter meter = newMeter();
                return new MeasuredFloor<TMeter>(new BotRun(content, setup, build, meter).PlayFloor(options.Steps), meter);
            };
            return isParallel ? setups.AsParallel().AsOrdered().Select(play) : setups.Select(play);
        }
    }
}
