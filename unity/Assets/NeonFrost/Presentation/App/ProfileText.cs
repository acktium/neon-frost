using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Schreibt und liest das Profil als Zeilen "name=wert", wie die Einstellungen. Was es nicht versteht, übergeht es: Eine
    /// alte oder beschädigte Datei darf den Start nie verhindern.
    /// </summary>
    internal static class ProfileText
    {
        private const string FirstName = "laeufe";
        private const string TotalPrefix = "summe.";
        private const string ClassPrefix = "sieg_klasse.";
        private const string PairPrefix = "sieg_duo.";
        private const string EndingPrefix = "ende.";
        private const string BossPrefix = "boss.";
        private const string WeaponPrefix = "waffe.";

        public static string Write(PlayerProfile profile)
        {
            var text = new StringBuilder();
            Line(text, FirstName, profile.RunsStarted);
            Line(text, "siege", profile.Wins);
            Line(text, "niederlagen", profile.Losses);
            Line(text, "bestzeit", profile.BestWinSeconds);
            Line(text, "tiefste_ebene", profile.DeepestFloor);
            Line(text, "rekord_gegner", profile.MostKills);
            Line(text, "rekord_credits", profile.MostCredits);
            Line(text, "rekord_boden", profile.FewestDowns);
            Line(text, "geheimklasse", profile.HasSecretClass ? 1 : 0);
            for (int i = 0; i < StatisticKinds.Count; i++)
            {
                Line(text, TotalPrefix + (StatisticKind)i, profile.Total((StatisticKind)i));
            }

            Lines(text, ClassPrefix, profile.WinsByClass);
            Lines(text, PairPrefix, profile.WinsByPair);
            Lines(text, EndingPrefix, profile.Endings);
            Lines(text, BossPrefix, profile.BossKills);
            Lines(text, WeaponPrefix, profile.WeaponKills);
            return text.ToString();
        }

        /// <summary>Falsch, wenn der Text gar kein Profil ist; dann soll die Sicherung gelten.</summary>
        public static bool IsProfile(string text)
        {
            return text.Contains(FirstName + "=", StringComparison.Ordinal);
        }

        public static PlayerProfile Read(string text)
        {
            var profile = new PlayerProfile();
            foreach (string line in text.Split('\n'))
            {
                int split = line.IndexOf('=');
                if (split > 0 && double.TryParse(line.Substring(split + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture,
                    out double value) && value > -2d && value < 1e15d)
                {
                    Set(profile, line.Substring(0, split), value);
                }
            }

            return profile;
        }

        private static void Set(PlayerProfile profile, string name, double value)
        {
            int count = (int)Math.Min(value, int.MaxValue);
            switch (name)
            {
                case FirstName:
                    profile.RunsStarted = count;
                    return;
                case "siege":
                    profile.Wins = count;
                    return;
                case "niederlagen":
                    profile.Losses = count;
                    return;
                case "bestzeit":
                    profile.BestWinSeconds = (float)value;
                    return;
                case "tiefste_ebene":
                    profile.DeepestFloor = count;
                    return;
                case "rekord_gegner":
                    profile.MostKills = count;
                    return;
                case "rekord_credits":
                    profile.MostCredits = count;
                    return;
                case "rekord_boden":
                    profile.FewestDowns = count;
                    return;
                case "geheimklasse":
                    profile.HasSecretClass = count > 0;
                    return;
            }

            if (name.StartsWith(TotalPrefix, StringComparison.Ordinal))
            {
                if (Enum.TryParse(name.Substring(TotalPrefix.Length), out StatisticKind kind)
                    && Enum.IsDefined(typeof(StatisticKind), kind))
                {
                    profile.Add(kind, value);
                }

                return;
            }

            Count(profile.WinsByClass, ClassPrefix, name, count);
            Count(profile.WinsByPair, PairPrefix, name, count);
            Count(profile.Endings, EndingPrefix, name, count);
            Count(profile.BossKills, BossPrefix, name, count);
            Count(profile.WeaponKills, WeaponPrefix, name, count);
        }

        private static void Count(IDictionary<string, int> counts, string prefix, string name, int count)
        {
            if (count > 0 && name.StartsWith(prefix, StringComparison.Ordinal))
            {
                counts[name.Substring(prefix.Length)] = count;
            }
        }

        private static void Line(StringBuilder text, string name, double value)
        {
            text.Append(name).Append('=').Append(value.ToString("0.###", CultureInfo.InvariantCulture)).Append('\n');
        }

        private static void Lines(StringBuilder text, string prefix, SortedDictionary<string, int> counts)
        {
            foreach (KeyValuePair<string, int> count in counts)
            {
                Line(text, prefix + count.Key, count.Value);
            }
        }
    }
}
