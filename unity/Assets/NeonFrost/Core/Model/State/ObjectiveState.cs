namespace NeonFrost.Core.Model
{
    /// <summary>Hält den Fortschritt eines Auftrags.</summary>
    public sealed class ObjectiveState
    {
        public ObjectiveStatus Status { get; internal set; }

        /// <summary>Erledigte Ziele.</summary>
        public int Progress { get; internal set; }

        /// <summary>Nötige Ziele.</summary>
        public int Total { get; internal set; } = 1;

        /// <summary>Ausgezahlte Credits; 0, solange er offen oder gescheitert ist.</summary>
        public int RewardCredits { get; internal set; }

        /// <summary>Wurde erledigt, ohne dass auf der Ebene je Alarm oder Fahndung war; nie auf einer Boss-Ebene.</summary>
        public bool WasSilent { get; internal set; }
    }
}
