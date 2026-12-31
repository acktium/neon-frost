using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Schreibt die Werte einer Waffe in eine Zeile, gelesen aus derselben Beschreibung, nach der sie im Spiel schießt.</summary>
    internal static class WeaponLine
    {
        /// <summary>"Türöffner: Schaden 7 x 9, 1,3 je s, Magazin 6, 6,9 m".</summary>
        public static string Of(UiTexts texts, WeaponDef weapon)
        {
            int shots = (int)weapon.Behavior.NumberOr("projectilesPerShot", 1f);
            string damage = UiNumbers.Short(weapon.Damage);
            string line = texts.Fill("menu.weapon_damage", "name", weapon.Name, "n",
                shots > 1 ? texts.Fill("menu.weapon_pellets", "n", texts.Number(shots), "m", damage) : damage);
            line += texts.Fill("menu.weapon_rate", "n", UiNumbers.Short(weapon.AttacksPerSecond));
            if (weapon.MagazineSize > 0)
            {
                line += texts.Fill("menu.weapon_magazine", weapon.MagazineSize);
            }

            float range = RangePxOf(weapon);
            return range > 0f ? line + texts.Fill("menu.weapon_range", "n", UiNumbers.Short(range / Sim.TilePx)) : line;
        }

        // Geworfenes nennt keine Reichweite, sondern Tempo und Flugzeit.
        private static float RangePxOf(WeaponDef weapon)
        {
            float flight = weapon.Behavior.NumberOr("speedPxPerSecond", 0f) * weapon.Behavior.NumberOr("flightSeconds", 0f);
            return weapon.Behavior.NumberOr("rangePx", weapon.Behavior.NumberOr("reachPx", flight));
        }
    }
}
