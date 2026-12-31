using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Macht bei hoher Fahndung ab und zu aus einer Streife eine Razzia: Es kommt niemand zusätzlich, aber jeder sieht zuerst in
    /// einem Versteck nahe am gemeldeten Ort nach. Wohin sie gehen, weiß nur, was die Polizei auch sonst weiß.
    /// </summary>
    internal static class AlarmRaid
    {
        private const string CancelledNotice = "notices.raid_cancelled";

        /// <summary>Zählt die Zeit bis zur nächsten Razzia; unter den nötigen Sternen beginnt sie von vorn.</summary>
        public static void Step(FloorContext c)
        {
            PoliceState police = c.Floor.Police;
            WantedTuning tuning = c.Tuning.Wanted;
            if (c.Run.Wanted.Stars < tuning.RaidFromStars)
            {
                police.HasRaidClock = false;
                Cancel(c);
                return;
            }

            if (!police.HasRaidClock)
            {
                police.HasRaidClock = true;
                police.RaidLeft = c.World.Range(tuning.RaidGapMinSeconds, tuning.RaidGapMaxSeconds);
            }

            police.RaidLeft = System.MathF.Max(0f, police.RaidLeft - c.Dt);
        }

        /// <summary>Entwarnung: Eine angesagte Razzia fällt nie still aus, denn die Brüder richten sich nach der Ansage.</summary>
        public static void Cancel(FloorContext c)
        {
            if (c.Floor.Police.IsRaidComing)
            {
                c.Floor.Police.IsRaidComing = false;
                c.Notice(CancelledNotice, importance: 2);
            }
        }

        /// <summary>Wird die Streife, die jetzt angekündigt wird, eine Razzia? Nur, wenn es am gemeldeten Ort Verstecke gibt.</summary>
        public static bool TryAnnounce(FloorContext c)
        {
            PoliceState police = c.Floor.Police;
            police.IsRaidComing = police.HasRaidClock && police.RaidLeft <= 0f && police.HasSearchPos
                && TryFindHideout(c, 0, out _);
            if (police.IsRaidComing)
            {
                // Die Uhr für die nächste beginnt mit dem nächsten Schritt neu.
                police.HasRaidClock = false;
            }

            return police.IsRaidComing;
        }

        /// <summary>Schickt den Polizisten mit dieser Nummer zu seinem Versteck; ohne eines bleibt es bei der üblichen Suche.</summary>
        public static void SendToHideout(FloorContext c, Npc npc, int number)
        {
            if (TryFindHideout(c, number, out Prop prop))
            {
                SearchMoves.Begin(c, npc, HideoutService.AccessTo(c, prop, npc.Pos), c.Tuning.Wanted.PatrolSearchSeconds);
            }
        }

        /// <summary>Das Versteck mit dieser Nummer, vom gemeldeten Ort aus gezählt: 0 ist das nächste.</summary>
        private static bool TryFindHideout(FloorContext c, int number, out Prop found)
        {
            Vec2 center = PoliceKnowledge.SearchPos(c);
            found = null;
            float after = -1f;
            for (int i = 0; i <= number; i++)
            {
                found = null;
                float best = c.Tuning.Wanted.RaidRangePx;
                foreach (Prop prop in c.Floor.PropList)
                {
                    float distance = Vec2.Distance(prop.Pos, center);
                    if (distance > after && distance <= best && !prop.IsDestroyed && HideoutService.IsHideout(prop))
                    {
                        found = prop;
                        best = distance;
                    }
                }

                if (found == null)
                {
                    return false;
                }

                after = best;
            }

            return true;
        }
    }
}
