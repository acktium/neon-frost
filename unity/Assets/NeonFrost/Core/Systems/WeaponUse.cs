using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Sammelt für einen Angriff alles, was vom Bruder kommt: Boni, Krit, Reichweite, Tarnung, Sprung. Die Vorschau rechnet
    /// mit denselben Funktionen.
    /// </summary>
    internal static class WeaponUse
    {
        /// <param name="flags">Leap, wenn der Schlag ein Sprunghieb ist.</param>
        public static AttackUse Create(FloorContext c, Player player, WeaponDef weapon, HitFlags flags)
        {
            PlayerTuning tuning = c.Tuning.Player;
            bool isMelee = weapon.Kind == WeaponKind.Melee;
            bool isLeap = (flags & HitFlags.Leap) != 0;
            float bonus = BonusOf(c.Sheet, c.Floor, c.Tuning, player, isMelee) * (isLeap ? tuning.LeapDamageFactor : 1f);
            float critChance = PlayerStats.Of(c, player, Stat.CritChance, 0f);
            if (critChance > 0f && c.Combat.Chance(critChance))
            {
                flags |= HitFlags.Crit;
                bonus *= PlayerStats.Of(c, player, Stat.CritDamage, 1f);
            }

            float reach = isMelee ? PlayerStats.Of(c, player, Stat.MeleeReach, 1f) : 1f;
            float knockback = weapon.KnockbackPxPerSecond;
            return new AttackUse
            {
                SourceId = player.Id,
                Side = SourceSide.Brother,
                Weapon = weapon,
                Origin = player.Pos,
                Direction = player.Facing,
                Damage = weapon.Damage,
                BonusFactor = bonus,
                AmbushFactor = player.Ability.IsCloaked ? player.Ability.AmbushFactor : 1f,
                Flags = flags,
                ReachFactor = isLeap ? reach * tuning.LeapReachFactor : reach,
                Knockback = isLeap ? knockback * tuning.LeapKnockbackFactor + tuning.LeapKnockbackBonusPxPerSecond : knockback,
                ExtraBounces = isMelee ? 0 : (int)PlayerStats.Of(c, player, Stat.ExtraBounces, 0f)
            };
        }

        /// <summary>Produkt aller dauernden Schadensboni ohne Krit und Sprung, noch ohne Deckel.</summary>
        public static float BonusOf(StatSheet sheet, FloorState floor, TuningSet tuning, Player player, bool isMelee)
        {
            float bonus = PlayerStats.Fill(sheet.Start(Stat.Damage, 1f), floor, tuning, player).Value;
            return isMelee ? bonus * PlayerStats.Fill(sheet.Start(Stat.MeleeDamage, 1f), floor, tuning, player).Value : bonus;
        }

        /// <summary>Beendet die Tarnung: Wer angreift, ist zu sehen.</summary>
        public static void BreakCloak(FloorContext c, Player player)
        {
            if (player.Ability.IsCloaked)
            {
                player.Ability.CloakLeft = 0f;
                player.Ability.AmbushFactor = 1f;
                c.Emit(new SimEvent(SimEventKind.CloakChanged, player.Id, pos: player.Pos));
            }
        }

        /// <summary>
        /// Eigener Stoß durch Rückschlag oder Sprung. Er kommt ungemindert an; playerKnockbackFactor gilt nur für fremde
        /// Treffer.
        /// </summary>
        public static void PushSelf(FloorContext c, Player player, Vec2 direction, float pxPerSecond)
        {
            // Schützt vor dem Teilen durch null.
            const float Least = 0.01f;
            if (pxPerSecond > 0f)
            {
                MotionService.Push(c, player, direction, pxPerSecond / MathF.Max(Least, c.Tuning.Combat.PlayerKnockbackFactor));
            }
        }
    }
}
