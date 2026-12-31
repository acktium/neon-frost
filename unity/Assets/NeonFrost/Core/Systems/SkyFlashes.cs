using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt das Wetterleuchten im Gewitter: Alle paar Sekunden blitzt der Himmel auf, kurz darauf grollt es aus einer
    /// zufälligen Richtung. Es trifft niemanden; Einschläge mit Warnring stehen in WeatherLightning.
    /// </summary>
    internal static class SkyFlashes
    {
        // So weit neben einem Bruder grollt der Donner: fern, aber hörbar.
        private const float ThunderNearPx = 420f;
        private const float ThunderFarPx = 760f;
        private const string ThunderSound = "thunder";

        internal static void Step(FloorContext c, WeatherState weather)
        {
            WeatherTuning tuning = c.Tuning.Weather;
            if (weather.ThunderLeft > 0f)
            {
                weather.ThunderLeft -= c.Dt;
                if (weather.ThunderLeft <= 0f)
                {
                    weather.ThunderLeft = 0f;
                    Thunder(c);
                }
            }

            if (weather.Storm <= tuning.SkyFlashFromStorm || weather.Rain <= weather.Snow)
            {
                // Das erste Leuchten eines Gewitters kommt erst nach einer Weile.
                weather.SkyFlashLeft = tuning.SkyFlashGapMinSeconds;
                return;
            }

            weather.SkyFlashLeft -= c.Dt;
            if (weather.SkyFlashLeft <= 0f)
            {
                weather.SkyFlashLeft = c.World.Range(tuning.SkyFlashGapMinSeconds, tuning.SkyFlashGapMaxSeconds);
                weather.ThunderLeft = c.World.Range(tuning.ThunderDelayMinSeconds, tuning.ThunderDelayMaxSeconds);
                c.Emit(new SimEvent(SimEventKind.SkyFlash));
            }
        }

        private static void Thunder(FloorContext c)
        {
            if (c.Floor.PlayerList.Count == 0)
            {
                return;
            }

            Vec2 offset = Vec2.FromAngle(c.World.Range(0f, MathUtil.TwoPi), c.World.Range(ThunderNearPx, ThunderFarPx));
            c.Emit(new SimEvent(SimEventKind.Sound, pos: c.Floor.PlayerList[0].Pos + offset, amount: 1f, key: ThunderSound));
        }
    }
}
