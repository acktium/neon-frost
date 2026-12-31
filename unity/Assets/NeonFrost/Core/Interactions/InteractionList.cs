using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>
    /// Nennt alle Handlungen der Aktionstaste in der Reihenfolge ihres Vorrangs: Aufhelfen zuerst, dann für Schleichende das
    /// Versteck, dann Funde, Dinge, Personen, Türen; danach Verstecke für alle und zuletzt Lampen. Zwei Ausnahmen, bei denen
    /// die Nähe entscheidet: Steht man näher an der Tür als am Ding, gilt die Tür; sonst wäre ein Schloss neben einem
    /// Automaten nie zu öffnen. Und eine Waffe am Boden, die man nur eintauscht, gilt erst, wenn man nicht direkt vor etwas
    /// anderem steht und ihr am nächsten ist.
    /// </summary>
    internal static class InteractionList
    {
        private static readonly ReviveInteraction Revive = new ReviveInteraction();
        private static readonly PickupInteraction Pickups = new PickupInteraction();
        private static readonly PropInteraction Things = new PropInteraction();
        private static readonly PersonInteraction People = new PersonInteraction();
        private static readonly DoorInteraction Doors = new DoorInteraction();

        private static readonly HideoutInteraction SneakyHideout = new HideoutInteraction(needsSneaking: true);
        private static readonly LampInteraction Lamps = new LampInteraction();

        private static readonly IReadOnlyList<Interaction> AfterPickups = new Interaction[] { Things, People, Doors };

        // Wer schon im Versteck steckt, kann damit nur aussteigen.
        private static readonly HideoutInteraction Hideouts = new HideoutInteraction(needsSneaking: false);

        public static bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            if (player.IsHidden)
            {
                return Hideouts.TryFind(c, player, out target);
            }

            if (Revive.TryFind(c, player, out target) || SneakyHideout.TryFind(c, player, out target))
            {
                return true;
            }

            bool isLying = Pickups.TryFind(c, player, out InteractionTarget lying);
            if (isLying && !IsLooseWeapon(c, c.Floor.FindPickup(lying.Id)))
            {
                target = lying;
                return true;
            }

            bool isOther = TryFindOther(c, player, out target);
            if (isLying && (!isOther || IsWeaponMeant(c, player, lying, target)))
            {
                target = lying;
            }

            return isLying || isOther || Hideouts.TryFind(c, player, out target) || Lamps.TryFind(c, player, out target);
        }

        private static bool TryFindOther(FloorContext c, Player player, out InteractionTarget target)
        {
            for (int i = 0; i < AfterPickups.Count; i++)
            {
                if (!AfterPickups[i].TryFind(c, player, out target))
                {
                    continue;
                }

                if (AfterPickups[i] == Things && Doors.TryFind(c, player, out InteractionTarget door)
                    && DistanceTo(c, player, door) < DistanceTo(c, player, target))
                {
                    target = door;
                }

                return true;
            }

            target = default;
            return false;
        }

        // Ware mit Preis liegt auf ihrem Platz und wird bewusst angesteuert.
        private static bool IsLooseWeapon(FloorContext c, Pickup pickup)
        {
            return pickup.PriceCredits == 0 && c.Content.Weapons.Contains(pickup.Item);
        }

        // Wer an einem Gerät oder vor einer Person steht, meint sie, auch wenn ihm eine Waffe zu Füßen liegt. Einen Schritt
        // weiter weg zählt nur noch, was näher ist; so bleibt jede Waffe erreichbar.
        private static bool IsWeaponMeant(FloorContext c, Player player, in InteractionTarget weapon, in InteractionTarget other)
        {
            float distance = DistanceTo(c, player, other);
            return distance > c.Tuning.Interaction.TouchRangePx && Vec2.Distance(weapon.Pos, player.Pos) <= distance;
        }

        // Bis zur Kante, nicht bis zur Mitte: Ein breites Gerät ist sonst scheinbar weit weg.
        private static float DistanceTo(FloorContext c, Player player, in InteractionTarget target)
        {
            if (target.Interaction == Doors)
            {
                RectF tile = c.Map.RectOf(c.Map.ToTile(target.Pos.X), c.Map.ToTile(target.Pos.Y));
                return Vec2.Distance(tile.ClosestPoint(player.Pos), player.Pos);
            }

            if (target.Interaction == Things)
            {
                return Vec2.Distance(PropInteraction.EdgeOf(c.Floor.FindProp(target.Id), player), player.Pos);
            }

            return Vec2.Distance(target.Pos, player.Pos) - c.Floor.FindNpc(target.Id).Radius;
        }
    }
}
