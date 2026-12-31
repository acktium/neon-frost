using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Auftritte gefährlicher Gegner: Schild, Ring, kurzes Innehalten. Datei: tuning/entrances.json.</summary>
    public sealed class EntranceTuning
    {
        internal EntranceTuning(FieldReader r)
        {
            RangePx = r.Float("rangePx", 100f, 2000f, "so nah an einem Bruder und in Sicht beginnt ein Auftritt; ein Boss immer");
            BossSeconds = r.Float("bossSeconds", 0.2f, 5f, "Dauer bei einem Boss; so lange steht er höchstens still");
            PsychoSeconds = r.Float("psychoSeconds", 0.2f, 5f, "Dauer bei einem Cyberpsycho");
            EliteSeconds = r.Float("eliteSeconds", 0.2f, 5f, "Dauer bei einer Elitetruppe");
            PauseSeconds = r.Float("pauseSeconds", 0f, 20f, "Ruhe bis zum nächsten Auftritt");
            EliteKinds = r.KeyList("eliteKinds", ContentKinds.Enemies, 1, 10, "diese Arten treten auf, wenn sie Implantate tragen");
            BossRingPx = r.Float("bossRingPx", 10f, 300f, "Radius des Rings um einen Boss");
            RingPx = r.Float("ringPx", 10f, 300f, "Radius des Rings um alle anderen");
        }

        public float RangePx { get; }
        public float BossSeconds { get; }
        public float PsychoSeconds { get; }
        public float EliteSeconds { get; }
        public float PauseSeconds { get; }
        public IReadOnlyList<string> EliteKinds { get; }
        public float BossRingPx { get; }
        public float RingPx { get; }
    }
}
