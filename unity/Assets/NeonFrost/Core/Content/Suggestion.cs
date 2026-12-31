using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>Findet zu einem vertippten Namen den ähnlichsten bekannten ("Meintest du ...?").</summary>
    public static class Suggestion
    {
        /// <summary>Der ähnlichste Kandidat oder null, wenn keiner nah genug liegt. Bei Gleichstand gewinnt der frühere.</summary>
        public static string Find(string typed, IEnumerable<string> candidates)
        {
            string wanted = typed.ToLowerInvariant();
            string best = null;
            int bestDistance = System.Math.Max(2, typed.Length / 3) + 1;
            foreach (string candidate in candidates)
            {
                int distance = Distance(wanted, candidate.ToLowerInvariant());
                if (distance < bestDistance && distance < candidate.Length)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>Editierdistanz: wie viele Zeichen eingefügt, gelöscht, ersetzt oder mit dem Nachbarn getauscht werden müssen.</summary>
        public static int Distance(string a, string b)
        {
            var table = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++)
            {
                table[i, 0] = i;
            }

            for (int j = 0; j <= b.Length; j++)
            {
                table[0, j] = j;
            }

            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int replace = table[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                    int best = System.Math.Min(replace, System.Math.Min(table[i - 1, j], table[i, j - 1]) + 1);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    {
                        best = System.Math.Min(best, table[i - 2, j - 2] + 1);
                    }

                    table[i, j] = best;
                }
            }

            return table[a.Length, b.Length];
        }
    }
}
