using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Defs.Blocks
{
    /// <summary>
    /// Listet geplante Bossangriffe, die noch niemand programmiert hat; zurzeit keine. Die Namen der gemeinsamen Felder
    /// benutzen die Angriffe selbst und die Prüfung der Ruhegrenzen.
    /// </summary>
    internal static class PlannedBossAttacks
    {
        public const string AnnounceField = "announceSeconds";
        public const string FuseField = "fuseSeconds";
        public const string RecoveryField = "recoverySeconds";
        public const string ProjectileSpeedField = "projectileSpeedPxPerSecond";
        public const string ProjectileRangeField = "projectileRangePx";

        public static readonly IReadOnlyList<PlannedBlock> All = Array.Empty<PlannedBlock>();
    }
}
