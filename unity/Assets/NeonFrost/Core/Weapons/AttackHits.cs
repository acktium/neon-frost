using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>Macht aus einem Angriff den Treffer an einer Figur; gemeinsam für alle Waffen, die sofort treffen.</summary>
    internal static class AttackHits
    {
        /// <param name="damageFactor">Faktor des Bausteins, etwa für das zweite Ziel eines Strahls; 1 ohne.</param>
        public static HitResult Strike(FloorContext c, in AttackUse use, Actor target, Vec2 direction, float damageFactor,
            HitFlags flags = HitFlags.None)
        {
            return DamageService.Apply(c, target, new HitRequest
            {
                SourceId = use.SourceId,
                Side = use.Side,
                Damage = use.Damage * damageFactor,
                Type = use.Weapon.DamageType,
                BonusFactor = use.BonusFactor,
                AmbushFactor = use.AmbushFactor,
                Flags = use.Flags | flags,
                Pos = target.Pos,
                Direction = direction,
                Knockback = use.Knockback,
                Weapon = use.Weapon
            });
        }

        /// <summary>
        /// Waffen, die sich ihre Ziele selbst suchen, verschonen aus der Hand eines Bruders den anderen Bruder und Passanten,
        /// die nichts getan haben. Wohin die Waffe springt, hat ja niemand gezielt.
        /// </summary>
        public static bool IsSpared(FloorContext c, in AttackUse use, Actor target)
        {
            if (!target.IsStanding || target.Id == use.SourceId)
            {
                return true;
            }

            if (use.Side != SourceSide.Brother)
            {
                return false;
            }

            return !(target is Npc npc) || npc.IsAlly || npc.Faction == Faction.Civil && !FactionRules.IsHostileToBrothers(c, npc);
        }
    }
}
