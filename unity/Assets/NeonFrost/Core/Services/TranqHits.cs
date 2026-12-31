using NeonFrost.Core.Api;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Sagt, was aus einem Betäubungspfeil wurde. Er macht nie Schaden: Wer einschläft, vergisst den Kampf und ruft niemanden;
    /// wer immun ist, hat den Schützen trotzdem bemerkt.
    /// </summary>
    internal static class TranqHits
    {
        /// <summary>Ergebnis nach den Wirkungen der Waffe: ohne Schlaf gilt das Ziel als immun.</summary>
        public static HitResult Outcome(Actor target, HitFlags flags)
        {
            if (!target.Status.Has(StatusKind.Asleep))
            {
                return HitResult.Nothing(flags | HitFlags.Immune);
            }

            if (target is Npc npc)
            {
                // Seine Ansage hat der Schlaf schon abgebrochen (StatusService).
                npc.Brain.Mood = NpcMood.Calm;
                npc.Brain.TargetId = 0;
                npc.Brain.Suspicion = 0f;
            }

            return HitResult.Nothing(flags);
        }

        /// <summary>Hat dieser Treffer einen Pfeil gemeldet, der nicht wirkte?</summary>
        public static bool IsResisted(in SimEvent hit)
        {
            return (hit.Flags & HitFlags.Immune) != 0 && hit.Key == DamageKeys.Of(Defs.DamageType.Tranq);
        }
    }
}
