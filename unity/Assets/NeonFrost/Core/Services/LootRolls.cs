using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Würfelt, welche Waffe, welches Item und welches Implantat es wird. Gelegt wird alles über LootService.Drop.</summary>
    internal static class LootRolls
    {
        // Mehr Stufen kennt WeaponDef nicht.
        private const int HighestTier = 3;

        /// <summary>Ein Item nach Gewicht; Heilung wird dabei knapp gehalten.</summary>
        public static void DropItem(FloorContext c, Vec2 pos)
        {
            ItemDef item = PickItem(c, c.Loot, forVending: false);
            if (item != null)
            {
                DropFree(c, item.Id, pos);
            }
        }

        /// <summary>
        /// Legt einen kostenlosen Fund hin, den niemand versprochen hat. Bezahltes und fest Zugesagtes geht über LootService.Drop.
        /// </summary>
        /// <returns>null, wenn der Baustein des Funds noch nicht programmiert ist.</returns>
        public static Pickup DropFree(FloorContext c, string item, Vec2 pos, int amount = 1)
        {
            ThinOutHealing(c, ref item, ref amount);
            return LootService.Drop(c, item, pos, amount);
        }

        /// <summary>Kostenlose Heilung ist knapp: Was nicht behalten wird, wird zu Munition oder ein paar Credits.</summary>
        public static void ThinOutHealing(FloorContext c, ref string item, ref int amount)
        {
            LootTuning tuning = c.Tuning.Loot;
            if (!IsHealing(c, item) || c.Loot.Chance(tuning.HealingKeepChance))
            {
                return;
            }

            bool isAmmo = c.Loot.Chance(0.5f);
            item = isAmmo ? PickupKeys.Ammo : PickupKeys.Credits;
            amount = isAmmo ? 1 : tuning.NoHealingCredits + tuning.NoHealingCreditsPerFloor * c.Floor.Number;
        }

        /// <summary>Die Waffe nahe dem Start der ersten Ebenen: eine, die noch kein Bruder trägt; leer, wenn sie alle haben.</summary>
        public static string PickEarlyGun(FloorContext c)
        {
            IReadOnlyList<string> guns = c.Floor.Number <= 1 ? c.Tuning.Loot.EarlyGunsFirstFloor : c.Tuning.Loot.EarlyGuns;
            var choice = new List<string>();
            for (int i = 0; i < guns.Count; i++)
            {
                if (c.Blocks.CanAppear(c.Content, guns[i]) && !IsCarried(c.Floor, guns[i]))
                {
                    choice.Add(guns[i]);
                }
            }

            return choice.Count > 0 ? c.Loot.Pick(choice) : "";
        }

        /// <summary>Zufälliges Item nach Beute- oder Automatengewicht; null, wenn keines programmiert ist.</summary>
        public static ItemDef PickItem(FloorContext c, Rng rng, bool forVending)
        {
            int total = 0;
            foreach (ItemDef item in c.Content.Items.All)
            {
                total += WeightOf(c, item, forVending);
            }

            int roll = total > 0 ? rng.RangeInt(0, total) : 0;
            foreach (ItemDef item in c.Content.Items.All)
            {
                roll -= WeightOf(c, item, forVending);
                if (roll < 0)
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>Legt eine Waffe hin, Schuss oder Nahkampf, deren Stufe mit Ebene und Bonus steigt.</summary>
        /// <param name="bonus">So oft zählt tierRollElite: 1 bei Elite, mehr bei Cyberpsychos und Bossen (tuning/loot).</param>
        public static void DropWeapon(FloorContext c, Vec2 pos, int bonus)
        {
            LootTuning tuning = c.Tuning.Loot;
            float roll = c.Loot.NextFloat() + tuning.TierRollPerFloor * c.Floor.Number + tuning.TierRollElite * bonus;
            int tier = roll > tuning.TierThreeRoll ? HighestTier : roll > tuning.TierTwoRoll ? 2 : 1;
            var choice = new List<string>();
            foreach (WeaponDef weapon in c.Content.Weapons.All)
            {
                if (weapon.Tier == tier && c.Blocks.CanAppear(c.Content, weapon.Id))
                {
                    choice.Add(weapon.Id);
                }
            }

            if (choice.Count > 0)
            {
                LootService.Drop(c, c.Loot.Pick(choice), pos);
            }
        }

        /// <summary>Zufällige programmierte Schusswaffe dieser Stufe; null, wenn es keine gibt.</summary>
        public static WeaponDef PickGun(FloorContext c, Rng rng, int tier, string except = "")
        {
            var choice = new List<WeaponDef>();
            foreach (WeaponDef weapon in c.Content.Weapons.All)
            {
                if (weapon.Kind == WeaponKind.Gun && weapon.Tier == tier && weapon.Id != except && c.Blocks.CanAppear(c.Content, weapon.Id))
                {
                    choice.Add(weapon);
                }
            }

            return choice.Count > 0 ? rng.Pick(choice) : null;
        }

        /// <summary>Legt ein Implantat hin, das nicht schon beide haben; gibt es keines mehr, dafür Credits.</summary>
        /// <returns>Falsch, wenn kein Implantat liegt, sondern nur Credits.</returns>
        public static bool DropMod(FloorContext c, Vec2 pos)
        {
            ModDef mod = PickMod(c, c.Loot);
            if (mod != null)
            {
                return LootService.Drop(c, PickupKeys.Mod, pos, mod: mod.Id) != null;
            }

            LootTuning tuning = c.Tuning.Loot;
            LootService.Drop(c, PickupKeys.Credits, pos, tuning.ModFallbackCredits + tuning.ModFallbackCreditsPerFloor * c.Floor.Number);
            return false;
        }

        /// <summary>Zufälliges Implantat, das mindestens einem Bruder noch fehlt und nirgends liegt; null, wenn es keines gibt.</summary>
        public static ModDef PickMod(FloorContext c, Rng rng, string except = "")
        {
            var choice = new List<ModDef>();
            foreach (ModDef mod in c.Content.Mods.All)
            {
                if (mod.Id != except && c.Blocks.CanOffer(mod) && IsMissing(c.Floor, mod.Id) && !IsLyingAround(c.Floor, mod.Id))
                {
                    choice.Add(mod);
                }
            }

            return choice.Count > 0 ? rng.Pick(choice) : null;
        }

        // Schild zählt mit: Auch er hält einen Bruder länger am Leben.
        private static bool IsHealing(FloorContext c, string item)
        {
            return c.Content.Items.Contains(item)
                && (c.Content.Items[item].Use.Has("health") || c.Content.Items[item].Use.Has("shield"));
        }

        private static bool IsCarried(FloorState floor, string gun)
        {
            foreach (Player player in floor.PlayerList)
            {
                foreach (WeaponSlot slot in player.Weapons.GunList)
                {
                    if (slot.Def.Id == gun)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsMissing(FloorState floor, string mod)
        {
            foreach (Player player in floor.PlayerList)
            {
                if (!player.Mods.Has(mod))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLyingAround(FloorState floor, string mod)
        {
            foreach (Pickup pickup in floor.PickupList)
            {
                if (!pickup.Removed && pickup.Mod == mod)
                {
                    return true;
                }
            }

            foreach (Pickup pickup in floor.NewPickups)
            {
                if (pickup.Mod == mod)
                {
                    return true;
                }
            }

            return false;
        }

        private static int WeightOf(FloorContext c, ItemDef item, bool forVending)
        {
            return !c.Blocks.CanAppear(c.Content, item.Id) ? 0 : forVending ? item.VendingWeight : item.LootWeight;
        }
    }
}
