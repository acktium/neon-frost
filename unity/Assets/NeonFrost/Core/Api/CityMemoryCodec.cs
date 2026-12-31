using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Api
{
    /// <summary>Liest das Stadtgedächtnis aus einem Spielstand; geschrieben wird es in SaveWriter.</summary>
    internal static class CityMemoryCodec
    {
        /// <summary>Spielstände von früher haben keines: Dann beginnt es wie in einem neuen Lauf.</summary>
        public static CityMemory Read(FieldReader run, CampfireTuning tuning)
        {
            FieldReader r = run.ObjectOrNull("city", "Stadtgedächtnis");
            var city = new CityMemory { BrotherTrust = tuning.BrotherTrustStart };
            if (r == null)
            {
                return city;
            }

            city.Trust = Value(r, "trust");
            city.Resistance = Value(r, "resistance");
            city.Festival = Value(r, "festival");
            city.Fear = Value(r, "fear");
            city.Ruin = Value(r, "ruin");
            city.Gang = Value(r, "gang");
            city.Police = Value(r, "police");
            city.BrotherTrust = r.Int("brotherTrust", 0, 100, "Vertrauen der Brüder");
            city.Quarrels = r.Int("quarrels", 0, 999, "Streite am Lagerfeuer");
            foreach (FieldReader decision in r.ObjectListOrEmpty("decisions", 99, "Antworten am Lagerfeuer"))
            {
                city.DecisionList.Add(new CityDecision(decision.Text("question", "Kennung der Frage"),
                    decision.Int("answer", 0, 1, "Antwort"), decision.Int("floor", 1, 99, "Ebene danach"),
                    decision.Bool("agreed", "waren sie sich einig?")));
            }

            return city;
        }

        private static int Value(FieldReader r, string name)
        {
            return r.Int(name, -100, 100, "Wert des Stadtgedächtnisses");
        }
    }
}
