using System;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Nennt die Zähler, die das Profil über alle Läufe zusammenzählt. Der Name steht in der Profildatei: nie umbenennen,
    /// Neues ans Ende.
    /// </summary>
    public enum StatisticKind
    {
        Kills,
        Psychos,
        Downs,
        Revives,
        ChipsUsed,
        EarnedCredits,
        SpentCredits,
        Implants,

        /// <summary>Gelaufener Weg in Pixeln.</summary>
        Distance,
        SecretRooms,
        Objectives,
        Floors,
        DamageDealt,
        DamageTaken,

        /// <summary>Gespielte Sekunden.</summary>
        PlaySeconds
    }

    /// <summary>Liest einen Zähler aus der Statistik eines Laufs.</summary>
    public static class StatisticKinds
    {
        public static int Count { get; } = Enum.GetValues(typeof(StatisticKind)).Length;

        public static double Of(RunStatistics statistics, StatisticKind kind)
        {
            switch (kind)
            {
                case StatisticKind.Kills: return statistics.Kills;
                case StatisticKind.Psychos: return statistics.Psychos;
                case StatisticKind.Downs: return statistics.Downs;
                case StatisticKind.Revives: return statistics.Revives;
                case StatisticKind.ChipsUsed: return statistics.ChipsUsed;
                case StatisticKind.EarnedCredits: return statistics.EarnedCredits;
                case StatisticKind.SpentCredits: return statistics.SpentCredits;
                case StatisticKind.Implants: return statistics.Implants;
                case StatisticKind.Distance: return statistics.DistancePx;
                case StatisticKind.SecretRooms: return statistics.SecretRooms;
                case StatisticKind.Objectives: return statistics.ObjectivesDone;
                case StatisticKind.Floors: return statistics.FloorsDone;
                case StatisticKind.DamageDealt: return statistics.DamageDealt;
                case StatisticKind.DamageTaken: return statistics.DamageTaken;
                case StatisticKind.PlaySeconds: return statistics.PlaySeconds;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "Diesen Zähler kennt niemand.");
            }
        }
    }
}
