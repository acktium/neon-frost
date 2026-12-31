using System;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Sammelt alle Heilungen einer Tötung im Nahkampf (Waffe und Implantat) und zahlt sie zusammen aus. Danach gilt für alle
    /// gemeinsam die längste ihrer Pausen (WeaponState.KillHealLeft).
    /// </summary>
    internal static class KillHealService
    {
        /// <summary>Merkt eine Heilung vor; während der Pause gibt es keine.</summary>
        public static void Add(Player player, float health, float pauseSeconds)
        {
            WeaponState weapons = player.Weapons;
            if (weapons.KillHealLeft > 0f)
            {
                return;
            }

            weapons.KillHealDue += health;
            weapons.KillHealPause = MathF.Max(weapons.KillHealPause, pauseSeconds);
        }

        /// <summary>Zahlt aus, was dieser Treffer brachte. Bei vollem Leben läuft die Pause nicht an: Es gab ja nichts.</summary>
        public static void Pay(FloorContext c, int sourceId)
        {
            if (!(c.Floor.FindActor(sourceId) is Player player) || player.Weapons.KillHealDue <= 0f)
            {
                return;
            }

            WeaponState weapons = player.Weapons;
            if (HealService.Heal(c, player, weapons.KillHealDue, player.Id) > 0f)
            {
                weapons.KillHealLeft = weapons.KillHealPause;
            }

            weapons.KillHealDue = 0f;
            weapons.KillHealPause = 0f;
        }
    }
}
