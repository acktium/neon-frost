using System.Collections.Generic;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Items
{
    /// <summary>
    /// Der einzige Weg, einem Bruder Items zu geben oder zu nehmen. Türen und Safes verbrauchen die Schlüsselkarte mit
    /// TryTake(player, PickupKeys.Keycard).
    /// </summary>
    internal static class Pockets
    {
        public static void Give(Player player, string item, int count = 1)
        {
            LoadoutService.AddItem(player.Inventory.ItemList, item, count);
        }

        /// <summary>Nimmt ein Stück; falsch, wenn keines da ist.</summary>
        public static bool TryTake(Player player, string item)
        {
            List<ItemStack> stacks = player.Inventory.ItemList;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].Item == item)
                {
                    TakeAt(player.Inventory, i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Verschiebt die Auswahl um Schritte im Kreis.</summary>
        public static void Select(Player player, int steps)
        {
            int count = player.Inventory.ItemList.Count;
            if (count > 0)
            {
                player.Inventory.Selected = ((player.Inventory.Selected + steps) % count + count) % count;
            }
        }

        // Ein leerer Stapel verschwindet. War er gewählt, gilt danach der erste; sonst bleibt dasselbe Item gewählt.
        private static void TakeAt(InventoryState inventory, int index)
        {
            inventory.ItemList[index].Count--;
            if (inventory.ItemList[index].Count > 0)
            {
                return;
            }

            inventory.ItemList.RemoveAt(index);
            if (inventory.Selected == index)
            {
                inventory.Selected = 0;
            }
            else if (inventory.Selected > index)
            {
                inventory.Selected--;
            }
        }
    }
}
