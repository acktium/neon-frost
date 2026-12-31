using NeonFrost.Core.Model;

namespace NeonFrost.Core.Api
{
    /// <summary>
    /// Fasst das Stadtgedächtnis zu dem zusammen, woran sich entscheidet, wie die Geschichte ausgeht. Welches Ende daraus folgt,
    /// steht nicht hier.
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

        public static CityFate Of(RunState run)
        {
            return new CityFate(run.City);
        }
    }
}
