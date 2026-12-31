using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält zu einer Kennung (Waffe, Boss), wie oft etwas im Lauf geschah.</summary>
    public sealed class StatisticCount
    {
        internal StatisticCount(string key, int count)
        {
            Key = key;
            Count = count;
        }

        public string Key { get; }
        public int Count { get; internal set; }

        /// <summary>Zählt eins dazu; Neues kommt ans Ende, darum ist die Reihenfolge in jedem gleichen Lauf dieselbe.</summary>
        internal static void AddTo(List<StatisticCount> counts, string key)
        {
            foreach (StatisticCount count in counts)
            {
                if (count.Key == key)
                {
                    count.Count++;
                    return;
                }
            }

            counts.Add(new StatisticCount(key, 1));
        }
    }
}
