using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Türen, Schlösser und Zellenbarrieren. Ihre Haltbarkeit steht in tuning/tiles. Datei: tuning/doors.json.</summary>
    public sealed class DoorTuning
    {
        internal DoorTuning(FieldReader r)
        {
            AutoOpenDistancePx = r.Float("autoOpenDistancePx", 10f, 200f, "Stehende öffnen eine Tür von selbst, wenn sie so nah sind");
            KeepOpenDistancePx = r.Float("keepOpenDistancePx", 10f, 200f, "solange jemand so nah ist, bleibt sie offen");
            OpenSeconds = r.Float("openSeconds", 0.5f, 60f, "so lange bleibt sie nach einem Bruder offen");
            NpcOpenSeconds = r.Float("npcOpenSeconds", 0.1f, 60f, "so lange bleibt sie nach anderen Figuren offen");
            MinOpenSeconds = r.Float("minOpenSeconds", 0f, 60f, "so lange bleibt sie offen, nachdem niemand mehr nah ist");
            SneakOpenSeconds = r.Float("sneakOpenSeconds", 0f, 10f, "Haltezeit, um geduckt leise zu öffnen");
            SneakCloseSeconds = r.Float("sneakCloseSeconds", 0f, 10f, "Haltezeit, um geduckt leise zu schließen");
            OpenNoiseRadiusPx = r.Float("openNoiseRadiusPx", 0f, 2000f, "Hörweite beim normalen Öffnen");
            SneakNoiseRadiusPx = r.Float("sneakNoiseRadiusPx", 0f, 2000f, "Hörweite beim leisen Öffnen");
            SlamNoiseRadiusPx = r.Float("slamNoiseRadiusPx", 0f, 2000f, "Hörweite, wenn sie im Lauf auffliegt");
            CloseNoiseRadiusPx = r.Float("closeNoiseRadiusPx", 0f, 2000f, "Hörweite beim Zufallen");
            LockpickSeconds = r.Float("lockpickSeconds", 0.5f, 60f, "Haltezeit, um ein Schloss zu knacken");
            LockpickNoiseRadiusPx = r.Float("lockpickNoiseRadiusPx", 0f, 2000f, "Hörweite eines Klicks beim Knacken");
            LockpickClickSeconds = r.Float("lockpickClickSeconds", 0.1f, 20f, "Abstand der Klicks");
            LockedMinHitDamage = r.Float("lockedMinHitDamage", 0f, 500f, "schwächere Treffer prallen an verriegelten Türen ab");
            UnlockedForFactions = r.EnumList<Faction>("unlockedForFactions", 1, 5, "diese Seiten gehen durch verriegelte Türen");
            HeldGapSeconds = r.Float("heldGapSeconds", 0f, 20f,
                "Abstand, in dem eine verriegelte Tür einen Treffer wieder abweist und es meldet");
        }

        public float AutoOpenDistancePx { get; }
        public float KeepOpenDistancePx { get; }
        public float OpenSeconds { get; }
        public float NpcOpenSeconds { get; }
        public float MinOpenSeconds { get; }
        public float SneakOpenSeconds { get; }
        public float SneakCloseSeconds { get; }
        public float OpenNoiseRadiusPx { get; }
        public float SneakNoiseRadiusPx { get; }
        public float SlamNoiseRadiusPx { get; }
        public float CloseNoiseRadiusPx { get; }
        public float LockpickSeconds { get; }
        public float LockpickNoiseRadiusPx { get; }
        public float LockpickClickSeconds { get; }
        public float LockedMinHitDamage { get; }
        public float HeldGapSeconds { get; }
        public IReadOnlyList<Faction> UnlockedForFactions { get; }
    }
}
