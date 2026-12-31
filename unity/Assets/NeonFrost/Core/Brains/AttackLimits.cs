using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Rechnet für den AttackDirector, wie viele Angriffe je Ebene zugleich erlaubt sind (tuning/calm).</summary>
    internal static class AttackLimits
    {
        /// <summary>Kein Platz mehr für ein weiteres Recht dieser Art gegen dieses Ziel.</summary>
        public static bool IsFull(FloorContext c, int targetId, AttackRightKind kind)
        {
            CalmTuning calm = c.Tuning.Calm;
            int floor = c.Floor.Number - 1;
            if (kind == AttackRightKind.Melee)
            {
                return AttackDirector.Count(c.Floor, kind, targetId) >= calm.BrawlersPerBrotherByFloor[floor];
            }

            return AttackDirector.Count(c.Floor, kind, targetId) >= calm.ShootersPerBrotherByFloor[floor]
                || CountRanged(c.Floor, c.Floor.FindActor(targetId) is Player) >= calm.ShootersTotalByFloor[floor];
        }

        /// <summary>
        /// Schützen gegen die Brüder oder gegen andere Figuren. Getrennt gezählt: Ein Kampf zwischen Gang und Polizei nimmt
        /// den Verbündeten der Brüder kein Recht weg und macht den Brüdern keinen Platz.
        /// </summary>
        private static int CountRanged(FloorState floor, bool againstBrothers)
        {
            int count = 0;
            List<AttackRight> rights = floor.Director.RightList;
            for (int i = 0; i < rights.Count; i++)
            {
                if (rights[i].Kind == AttackRightKind.Ranged && floor.FindActor(rights[i].TargetId) is Player == againstBrothers)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
