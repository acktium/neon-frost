using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Api
{
    /// <summary>
    /// Sagt der Anzeige, was ein Fund oder eine Ware den Bruder außer Credits kostet, bevor er zugreift. Ändert nie etwas.
    /// </summary>
    public static class PickupPreview
    {
        /// <summary>Waffe, die der Bruder für diese hergäbe; null, wenn er noch Platz hat oder es keine Waffe ist.</summary>
        public static WeaponDef ReplacedWeapon(GameSession session, Player player, Pickup pickup)
        {
            return session.Content.Weapons.Contains(pickup.Item)
                ? PickupService.ReplacedBy(player, session.Content.Weapons[pickup.Item]) : null;
        }

        /// <summary>Das andere Implantat, das der Doc nach diesem Kauf wegpackt; null, wenn es keines gibt.</summary>
        public static ModDef ModLostByBuying(GameSession session, Pickup pickup)
        {
            foreach (Station station in session.Floor.Stations.StationList)
            {
                if (station.Level.Kind != StationKind.Doc || !station.OfferList.Contains(pickup.Id))
                {
                    continue;
                }

                for (int i = 0; i < station.OfferList.Count; i++)
                {
                    Pickup other = session.Floor.FindPickup(station.OfferList[i]);
                    if (other != null && other.Id != pickup.Id && other.Mod.Length > 0)
                    {
                        return session.Content.Mods[other.Mod];
                    }
                }
            }

            return null;
        }
    }
}
