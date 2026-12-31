using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>
    /// Rechnet vor, was eine Waffe in der Hand dieses Bruders anrichtet, mit derselben Bonusrechnung wie der echte Angriff.
    /// Krit ist gemittelt; Körperart und Überraschung hängen vom Ziel ab und fehlen. Nur Lesefunktionen.
    /// </summary>
    internal static class DamagePreview
    {
        /// <summary>Durchschnittlicher Faktor auf den Waffenschaden, jeder Angriff für sich gedeckelt.</summary>
        public static float FactorOf(FloorState floor, TuningSet tuning, Player player, WeaponDef weapon)
        {
            var sheet = new StatSheet();
            float bonus = WeaponUse.BonusOf(sheet, floor, tuning, player, weapon.Kind == WeaponKind.Melee);
            float chance = MathUtil.Clamp01(PlayerStats.Fill(sheet.Start(Stat.CritChance, 0f), floor, tuning, player).Value);
            float crit = PlayerStats.Fill(sheet.Start(Stat.CritDamage, 1f), floor, tuning, player).Value;
            float cap = tuning.Combat.MaxDamageFactor;
            return MathF.Min(cap, bonus) * (1f - chance) + MathF.Min(cap, bonus * crit) * chance;
        }

        /// <summary>Schaden eines Schusses mit allen Geschossen oder eines Schlags gegen ein Ziel.</summary>
        public static float PerAttack(FloorState floor, TuningSet tuning, Player player, WeaponDef weapon)
        {
            return weapon.DamagePerAttack * FactorOf(floor, tuning, player, weapon);
        }

        /// <summary>Schaden je Sekunde samt Nachladen gegen ein Ziel.</summary>
        public static float PerSecond(FloorState floor, TuningSet tuning, Player player, WeaponDef weapon)
        {
            return weapon.SustainedDamagePerSecond * FactorOf(floor, tuning, player, weapon);
        }
    }
}
