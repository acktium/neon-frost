using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.App
{
    /// <summary>Nennt die Bestwerte, die ein Lauf aufgestellt hat. Der allererste Lauf stellt keine auf.</summary>
    [Flags]
    public enum RunRecords
    {
        None = 0,
        Floor = 1,
        Kills = 2,
        Credits = 4,
        Time = 8,
        Downs = 16
    }

    /// <summary>
    /// Führt das Profil fort. Verbucht wird immer nur, was seit der letzten Buchung dazukam; darum darf jede Stelle buchen, und
    /// eine neu begonnene Ebene zählt nichts doppelt.
    /// </summary>
    public sealed class ProfileBook
    {
        private readonly ISaveStore _store;
        private readonly bool _isCounting;
        private readonly double[] _booked = new double[StatisticKinds.Count];
        private readonly Dictionary<string, int> _bookedBosses = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _bookedWeapons = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <param name="isCounting">Falsch bei Probeläufen: Das Profil ist zu sehen, aber es zählt nichts dazu.</param>
        public ProfileBook(ISaveStore store, bool isCounting)
        {
            _store = store;
            _isCounting = isCounting;
            Profile = SaveReader.TryRead(store, SaveNames.Profile, ProfileText.IsProfile, out string text, out _)
                ? ProfileText.Read(text)
                : new PlayerProfile();
        }

        public PlayerProfile Profile { get; }

        /// <summary>Ein neuer Lauf hat begonnen.</summary>
        public bool Begin(GameSession session)
        {
            Forget();
            if (!_isCounting)
            {
                return true;
            }

            Profile.RunsStarted++;
            return Book(session);
        }

        /// <summary>Ein Lauf geht aus der Datei weiter: Was er schon gezählt hatte, ist verbucht.</summary>
        public void Continue(GameSession session)
        {
            Forget();
            Note(session.Run.Statistics, isNew: false);
        }

        /// <summary>Verbucht alles seit der letzten Buchung und speichert. Falsch, wenn Speichern nicht ging.</summary>
        public bool Book(GameSession session)
        {
            if (!_isCounting)
            {
                return true;
            }

            Note(session.Run.Statistics, isNew: true);
            return Save();
        }

        /// <summary>Schließt den Lauf ab und nennt seine Bestwerte.</summary>
        public RunRecords End(GameSession session, bool isWon)
        {
            if (!_isCounting)
            {
                return RunRecords.None;
            }

            RunState run = session.Run;
            bool isFirst = Profile.Wins + Profile.Losses == 0;
            RunRecords records = isWon ? EndWon(run) : EndLost(run);
            if (run.Statistics.Kills > Profile.MostKills)
            {
                Profile.MostKills = run.Statistics.Kills;
                records |= RunRecords.Kills;
            }

            if (run.Statistics.EarnedCredits > Profile.MostCredits)
            {
                Profile.MostCredits = run.Statistics.EarnedCredits;
                records |= RunRecords.Credits;
            }

            Profile.DeepestFloor = Math.Max(Profile.DeepestFloor, isWon ? run.Floor : ReachedBy(run));
            Book(session);
            return isFirst ? RunRecords.None : records;
        }

        /// <summary>Die Geheimklasse bleibt für immer offen.</summary>
        public bool UnlockSecretClass()
        {
            Profile.HasSecretClass = true;
            return Save();
        }

        // Nach einem Rückfall zählt die Ebene, die sie schon erreicht hatten.
        private static int ReachedBy(RunState run)
        {
            return Math.Max(run.Floor, run.HighestFloorDone + 1);
        }

        private RunRecords EndLost(RunState run)
        {
            Profile.Losses++;
            return ReachedBy(run) > Profile.DeepestFloor ? RunRecords.Floor : RunRecords.None;
        }

        private RunRecords EndWon(RunState run)
        {
            RunRecords records = RunRecords.None;
            float seconds = run.Statistics.PlaySeconds;
            if (Profile.Wins == 0 || seconds < Profile.BestWinSeconds)
            {
                records |= Profile.Wins > 0 ? RunRecords.Time : RunRecords.None;
                Profile.BestWinSeconds = seconds;
            }

            if (Profile.FewestDowns < 0 || run.Statistics.Downs < Profile.FewestDowns)
            {
                records |= Profile.FewestDowns >= 0 ? RunRecords.Downs : RunRecords.None;
                Profile.FewestDowns = run.Statistics.Downs;
            }

            Profile.Wins++;
            PlayerProfile.Add(Profile.Endings, run.Ending, 1);
            string big = run.LoadoutOf(BrotherId.Big)?.Class;
            string small = run.LoadoutOf(BrotherId.Small)?.Class;
            CountWin(big);
            CountWin(small);
            if (big != null && small != null)
            {
                bool isSorted = string.CompareOrdinal(big, small) <= 0;
                PlayerProfile.Add(Profile.WinsByPair, isSorted ? big + "+" + small : small + "+" + big, 1);
            }

            return records;
        }

        private void CountWin(string playable)
        {
            if (playable != null)
            {
                PlayerProfile.Add(Profile.WinsByClass, playable, 1);
            }
        }

        private void Forget()
        {
            Array.Clear(_booked, 0, _booked.Length);
            _bookedBosses.Clear();
            _bookedWeapons.Clear();
        }

        // Der verbuchte Stand sinkt nie: Nach "Ebene neu starten" zählt erst wieder, was über ihn hinausgeht.
        private void Note(RunStatistics statistics, bool isNew)
        {
            for (int i = 0; i < _booked.Length; i++)
            {
                double now = StatisticKinds.Of(statistics, (StatisticKind)i);
                if (now > _booked[i])
                {
                    Profile.Add((StatisticKind)i, isNew ? now - _booked[i] : 0d);
                    _booked[i] = now;
                }
            }

            Note(statistics.BossKills, _bookedBosses, Profile.BossKills, isNew);
            Note(statistics.WeaponKills, _bookedWeapons, Profile.WeaponKills, isNew);
        }

        private static void Note(IReadOnlyList<StatisticCount> counts, Dictionary<string, int> booked,
            IDictionary<string, int> totals, bool isNew)
        {
            foreach (StatisticCount count in counts)
            {
                booked.TryGetValue(count.Key, out int before);
                if (count.Count <= before)
                {
                    continue;
                }

                booked[count.Key] = count.Count;
                if (isNew)
                {
                    PlayerProfile.Add(totals, count.Key, count.Count - before);
                }
            }
        }

        private bool Save()
        {
            return _store.TrySave(SaveNames.Profile, ProfileText.Write(Profile));
        }
    }
}
