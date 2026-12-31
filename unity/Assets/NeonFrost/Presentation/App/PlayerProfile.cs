using System;
using System.Collections.Generic;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Hält, was über alle Läufe hinweg bleibt: Summen, Bestwerte, Siege und die Geheimklasse. ProfileBook schreibt es fort,
    /// ProfileText macht eine Datei daraus.
    /// </summary>
    public sealed class PlayerProfile
    {
        private readonly double[] _totals = new double[StatisticKinds.Count];

        public int RunsStarted { get; internal set; }
        public int Wins { get; internal set; }
        public int Losses { get; internal set; }

        /// <summary>Kürzeste Spielzeit eines Siegs in Sekunden; 0 ohne Sieg.</summary>
        public float BestWinSeconds { get; internal set; }

        public int DeepestFloor { get; internal set; }
        public int MostKills { get; internal set; }
        public int MostCredits { get; internal set; }

        /// <summary>Wenigste Niedergänge bei einem Sieg; -1 ohne Sieg.</summary>
        public int FewestDowns { get; internal set; } = -1;

        /// <summary>Wahr, sobald die Geheimklasse freigeschaltet ist.</summary>
        public bool HasSecretClass { get; internal set; }

        /// <summary>Siege je Klasse; Kennungen aus classes.</summary>
        public SortedDictionary<string, int> WinsByClass { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Siege je Duo; beide Kennungen alphabetisch mit + verbunden.</summary>
        public SortedDictionary<string, int> WinsByPair { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Wie oft jedes Ende kam; Kennungen aus tuning/endings.json.</summary>
        public SortedDictionary<string, int> Endings { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        public SortedDictionary<string, int> BossKills { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public SortedDictionary<string, int> WeaponKills { get; } = new SortedDictionary<string, int>(StringComparer.Ordinal);

        public double Total(StatisticKind kind)
        {
            return _totals[(int)kind];
        }

        internal void Add(StatisticKind kind, double amount)
        {
            _totals[(int)kind] += amount;
        }

        internal static void Add(IDictionary<string, int> counts, string key, int amount)
        {
            counts.TryGetValue(key, out int before);
            counts[key] = before + amount;
        }

        /// <summary>Eintrag mit der größten Zahl, bei Gleichstand der erste; null, wenn es keinen gibt.</summary>
        internal static string Highest(IEnumerable<KeyValuePair<string, int>> counts)
        {
            string best = null;
            int most = 0;
            foreach (KeyValuePair<string, int> count in counts)
            {
                if (count.Value > most)
                {
                    best = count.Key;
                    most = count.Value;
                }
            }

            return best;
        }
    }
}
