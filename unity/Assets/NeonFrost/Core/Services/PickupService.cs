using System;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Items;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Der einzige Weg, etwas aufzuheben oder zu kaufen. Was nichts brächte, bleibt liegen und kostet nichts; Preview und
    /// Ausführung fragen dieselbe Refusal. Lose Credits und Munition fliegen von selbst heran (StepLoose).
    /// </summary>
    internal static class PickupService
    {
        private const string NoMelee = "fist";

        /// <summary>Textschlüssel des Grundes, warum es nichts brächte; null heißt: nehmen. Reine Lesefunktion, auch für Preview.</summary>
        public static string Refusal(FloorContext c, Player player, Pickup pickup)
        {
            string useless = Uselessness(c, player, pickup);
            return useless ?? (CreditService.PriceOf(c.Floor, pickup) > c.Run.Credits ? RefusalKeys.TooExpensive : null);
        }

        /// <summary>Nimmt oder kauft den Fund und markiert ihn als entfernt; falsch, wenn es nicht ging.</summary>
        public static bool TryTake(FloorContext c, Player player, Pickup pickup)
        {
            if (pickup.Removed || Refusal(c, player, pickup) != null)
            {
                return false;
            }

            int price = CreditService.PriceOf(c.Floor, pickup);
            if (price > 0 && !CreditService.TrySpend(c, price, player))
            {
                return false;
            }

            pickup.Removed = true;
            int amount = Receive(c, player, pickup);
            c.Emit(new SimEvent(SimEventKind.PickedUp, player.Id, pickup.Id, pickup.Pos, amount: amount, amount2: price,
                key: pickup.Item));
            return true;
        }

        /// <summary>Ob ein Fund von selbst aufgesammelt wird; alles andere braucht die Aktionstaste.</summary>
        public static bool IsLoose(Pickup pickup)
        {
            return pickup.PriceCredits == 0
                && (pickup.Item == PickupKeys.Ammo || pickup.Item == PickupKeys.Credits || pickup.Item == PickupKeys.DataChip);
        }

        /// <summary>Lässt lose Funde zum nächsten stehenden Bruder fliegen, der etwas davon hat, und sammelt sie auf.</summary>
        public static void StepLoose(FloorContext c)
        {
            foreach (Pickup pickup in c.Floor.PickupList)
            {
                if (pickup.Removed || !IsLoose(pickup))
                {
                    continue;
                }

                Player player = FindCollector(c, pickup, out float distance);
                if (player == null)
                {
                    continue;
                }

                LootTuning loot = c.Tuning.Loot;
                if (distance > loot.PickupRangePx && pickup.AgeSeconds >= loot.MagnetDelaySeconds)
                {
                    float step = MathF.Min(distance, loot.MagnetSpeedPxPerSecond * c.Dt);
                    pickup.Pos += (player.Pos - pickup.Pos) / distance * step;
                    distance -= step;
                }

                if (distance <= loot.PickupRangePx)
                {
                    TryTake(c, player, pickup);
                }
            }
        }

        private static Player FindCollector(FloorContext c, Pickup pickup, out float distance)
        {
            Player best = null;
            distance = float.MaxValue;
            foreach (Player player in c.Floor.PlayerList)
            {
                float candidate = Vec2.Distance(player.Pos, pickup.Pos);
                float range = PlayerStats.Of(c, player, Stat.CreditPickupRange, c.Tuning.Loot.CreditMagnetRangePx);
                if (player.IsStanding && candidate <= range && candidate < distance && Uselessness(c, player, pickup) == null)
                {
                    best = player;
                    distance = candidate;
                }
            }

            return best;
        }

        private static string Uselessness(FloorContext c, Player player, Pickup pickup)
        {
            if (pickup.Item == PickupKeys.Mod)
            {
                return player.Mods.Has(pickup.Mod) ? RefusalKeys.ModOwned : null;
            }

            if (pickup.Item == PickupKeys.Ammo)
            {
                return AmmoGain(c, player, false) > 0 ? null : RefusalKeys.AmmoFull;
            }

            if (!c.Content.Weapons.Contains(pickup.Item))
            {
                return null;
            }

            WeaponDef weapon = c.Content.Weapons[pickup.Item];
            if (weapon.Kind == WeaponKind.Melee)
            {
                return player.Weapons.Melee.Id == weapon.Id ? RefusalKeys.SameWeapon : null;
            }

            WeaponSlot same = FindGun(player, weapon.Id);
            if (same == null)
            {
                return null;
            }

            return weapon.HasEndlessAmmo ? RefusalKeys.SameWeapon : SameGunGain(c, player, same, pickup) > 0 ? null : RefusalKeys.AmmoFull;
        }

        /// <summary>Gibt den Inhalt; Ergebnis ist die Menge für die Anzeige.</summary>
        private static int Receive(FloorContext c, Player player, Pickup pickup)
        {
            switch (pickup.Item)
            {
                case PickupKeys.Credits:
                    return ReceiveCredits(c, player, pickup.Amount);
                case PickupKeys.DataChip:
                    LootTuning loot = c.Tuning.Loot;
                    return ReceiveCredits(c, player, loot.ModFallbackCredits + loot.ModFallbackCreditsPerFloor * c.Run.Floor);
                case PickupKeys.Ammo:
                    return AmmoGain(c, player, true);
                case PickupKeys.Mod:
                    PassiveService.InstallMod(c, player, c.Content.Mods[pickup.Mod], isNew: true);
                    return 1;
            }

            if (c.Content.Weapons.Contains(pickup.Item))
            {
                WeaponDef weapon = c.Content.Weapons[pickup.Item];
                return weapon.Kind == WeaponKind.Melee ? ReceiveMelee(c, player, weapon) : ReceiveGun(c, player, weapon, pickup);
            }

            Pockets.Give(player, pickup.Item, pickup.Amount);
            return pickup.Amount;
        }

        // Bruchteile gehen nicht verloren: Bei kleinen Funden wäre der Aufschlag des Geldmagneten sonst weg.
        private static int ReceiveCredits(FloorContext c, Player player, int amount)
        {
            float total = amount * PlayerStats.Of(c, player, Stat.CreditGain, 1f) + player.Inventory.CreditRemainder;
            int whole = (int)total;
            player.Inventory.CreditRemainder = total - whole;
            CreditService.Earn(c, whole, player);
            return whole;
        }

        /// <summary>Munition für alle Waffen: ein Anteil von maxAmmo; samt Magazin trägt man höchstens das Doppelte davon.</summary>
        /// <param name="isGiven">Falsch rechnet nur aus, wie viel es brächte.</param>
        public static int AmmoGain(FloorContext c, Player player, bool isGiven)
        {
            float factor = c.Tuning.Economy.AmmoMagazineFraction * PlayerStats.Of(c, player, Stat.AmmoGain, 1f);
            int sum = 0;
            foreach (WeaponSlot gun in player.Weapons.GunList)
            {
                int gain = gun.Def.HasEndlessAmmo ? 0 : Capped(gun, (int)(gun.Def.MaxAmmo * factor));
                sum += gain;
                gun.Reserve += isGiven ? gain : 0;
            }

            return sum;
        }

        private static int SameGunGain(FloorContext c, Player player, WeaponSlot gun, Pickup pickup)
        {
            int inside = AmmoOf(gun.Def, pickup) + MagazineOf(gun.Def, pickup);
            return Capped(gun, (int)(inside * PlayerStats.Of(c, player, Stat.AmmoGain, 1f)));
        }

        private static int Capped(WeaponSlot gun, int gain)
        {
            return System.Math.Max(0, System.Math.Min(gain, gun.Def.MaxAmmo * 2 - gun.Magazine - gun.Reserve));
        }

        private static int AmmoOf(WeaponDef def, Pickup pickup)
        {
            return pickup.Ammo < 0 ? def.FullReserve : pickup.Ammo;
        }

        private static int MagazineOf(WeaponDef def, Pickup pickup)
        {
            return pickup.Magazine < 0 ? def.MagazineSize : pickup.Magazine;
        }

        private static WeaponSlot FindGun(Player player, string weapon)
        {
            foreach (WeaponSlot gun in player.Weapons.GunList)
            {
                if (gun.Def.Id == weapon)
                {
                    return gun;
                }
            }

            return null;
        }

        /// <summary>Welche Waffe der Bruder hergäbe, wenn er diese nähme; null, wenn noch Platz ist. Auch für die Anzeige.</summary>
        public static WeaponDef ReplacedBy(Player player, WeaponDef weapon)
        {
            WeaponState weapons = player.Weapons;
            if (weapon.Kind == WeaponKind.Melee)
            {
                return weapons.Melee.Id == NoMelee || weapons.Melee.Id == weapon.Id ? null : weapons.Melee;
            }

            return weapons.GunList.Count < WeaponState.MaxGuns || FindGun(player, weapon.Id) != null ? null : weapons.Active.Def;
        }

        private static int ReceiveMelee(FloorContext c, Player player, WeaponDef weapon)
        {
            WeaponDef old = ReplacedBy(player, weapon);
            if (old != null)
            {
                Pickup dropped = LootService.Drop(c, old.Id, player.Pos);
                if (dropped != null)
                {
                    dropped.IsLaidDown = true;
                }
            }

            player.Weapons.Melee = weapon;
            player.Weapons.Heat = 0f;
            player.Weapons.HeatLock = 0f;
            return 1;
        }

        private static int ReceiveGun(FloorContext c, Player player, WeaponDef weapon, Pickup pickup)
        {
            WeaponState weapons = player.Weapons;
            WeaponSlot same = FindGun(player, weapon.Id);
            if (same != null)
            {
                int gain = SameGunGain(c, player, same, pickup);
                same.Reserve += gain;
                return gain;
            }

            var slot = new WeaponSlot(weapon) { Reserve = AmmoOf(weapon, pickup), Magazine = MagazineOf(weapon, pickup) };
            weapons.Charge = 0f;
            if (ReplacedBy(player, weapon) == null)
            {
                weapons.GunList.Add(slot);
                weapons.ActiveGun = weapons.GunList.Count - 1;
                return 1;
            }

            DropGun(c, player, weapons.Active);
            weapons.GunList[weapons.ActiveGun] = slot;
            return 1;
        }

        // Eine leere Waffe verschwindet: Sie brächte niemandem etwas.
        private static void DropGun(FloorContext c, Player player, WeaponSlot gun)
        {
            if (gun.Magazine <= 0 && !gun.HasReserve)
            {
                return;
            }

            Pickup dropped = LootService.Drop(c, gun.Def.Id, player.Pos);
            if (dropped != null)
            {
                dropped.Ammo = gun.Reserve;
                dropped.Magazine = gun.Magazine;
                dropped.IsLaidDown = true;
            }
        }
    }
}
