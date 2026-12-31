using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Api
{
    /// <summary>
    /// Fasst das Stadtgedächtnis zu dem zusammen, woran sich entscheidet, wie die Geschichte ausgeht. Welches Ende daraus folgt,
    /// sagt EndingRules.
    /// </summary>
    public readonly struct CityFate
    {
        // Von diesem Vertrauen der Brüder an hilft es der Stadt, je Zehnerschritt einmal.
        private const int NeutralTrust = 50;
        private const int TrustPerPoint = 10;

        /// <summary>Wie sehr die Brüder die Stadt retten: Vertrauen, Widerstand, Fest und ihr eigener Zusammenhalt.</summary>
        public readonly int Rescue;

        /// <summary>Wie sehr sie sie verdammen: Zerstörung und Angst.</summary>
        public readonly int Doom;

        /// <summary>Wie sehr sie sie übernehmen: Gangs und Polizei, dazu die Hälfte dessen, was Verdammen dem Retten voraus hat.</summary>
        public readonly int Takeover;

        /// <summary>Vertrauen der Brüder zueinander, 0 bis 100.</summary>
        public readonly int BrotherTrust;

        public readonly int Quarrels;

        private CityFate(CityMemory city)
        {
            Rescue = city.Trust + city.Resistance + city.Festival + System.Math.Max(0, city.BrotherTrust - NeutralTrust) / TrustPerPoint;
            Doom = city.Ruin + city.Fear;
            Takeover = city.Gang + city.Police + System.Math.Max(0, Doom - Rescue) / 2;
            BrotherTrust = city.BrotherTrust;
            Quarrels = city.Quarrels;
        }

        /// <summary>
        /// Der Weg mit dem größten Wert, sofern er weit genug führt. Halten sich Retten und ein böser Weg die Waage, bleibt es
        /// offen; zwischen den beiden bösen entscheidet dann das Übernehmen.
        /// </summary>
        /// <param name="least">Ab diesem Wert zählt ein Weg.</param>
        public CityPath PathFrom(int least)
        {
            int evil = System.Math.Max(Doom, Takeover);
            if (System.Math.Max(Rescue, evil) < least || Rescue == evil)
            {
                return CityPath.Open;
            }

            return Rescue > evil ? CityPath.Rescue : Takeover >= Doom ? CityPath.Takeover : CityPath.Doom;
        }

        public static CityFate Of(RunState run)
        {
            return new CityFate(run.City);
        }
    }
}
