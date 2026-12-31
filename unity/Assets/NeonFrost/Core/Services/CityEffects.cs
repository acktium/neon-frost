using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Rechnet aus dem Stadtgedächtnis, was auf einer Ebene gilt. Spiel und Vorschau am Lagerfeuer benutzen dieselbe Rechnung.
    /// </summary>
    internal readonly struct CityEffects
    {
        public readonly float PriceFactor;
        public readonly float CrimeHeatFactor;
        public readonly float GangHealthFactor;

        /// <summary>Lebensanteil, den jeder Bruder zu Beginn der Ebene dazubekommt.</summary>
        public readonly float StartHealthFraction;

        public readonly bool HasGangTruce;

        private CityEffects(CityEffectTuning tuning, CityMemory city, CampfireAnswerDef fresh)
        {
            bool isDark = fresh != null && fresh.ClosesShops;
            bool isDear = isDark || city.Fear >= tuning.DearFromFear || city.Gang >= tuning.DearFromGang;
            bool isCheap = city.Trust >= tuning.CheapFromTrust || city.Festival >= tuning.CheapFromFestival;
            PriceFactor = isDear ? tuning.DearFactor : isCheap ? tuning.CheapFactor : 1f;
            CrimeHeatFactor = city.Police >= tuning.WatchedFromPolice ? tuning.WatchedHeatFactor
                : city.Police <= tuning.UnknownToPolice ? tuning.UnknownHeatFactor : 1f;
            GangHealthFactor = city.Gang >= tuning.StrongFromGang ? tuning.GangHealthFactor : 1f;
            StartHealthFraction = (fresh == null ? 0f : fresh.HealthFraction)
                + (city.Resistance >= tuning.HealFromResistance ? tuning.HealFraction : 0f);
            HasGangTruce = fresh != null && fresh.HasGangTruce;
        }

        /// <param name="floor">Ebene, für die gefragt wird; eine Antwort wirkt unmittelbar nur auf der danach.</param>
        public static CityEffects Of(CampfireTuning tuning, CityMemory city, int floor)
        {
            return new CityEffects(tuning.Effects, city, CampfireService.AnswerOf(tuning, city.DecisionFor(floor)));
        }
    }
}
