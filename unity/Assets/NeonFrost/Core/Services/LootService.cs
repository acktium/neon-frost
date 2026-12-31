using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Lässt Funde fallen und würfelt, was es ist. Funde mit nur geplantem Baustein (BlockLibrary.CanAppear, CanOffer)
    /// erscheinen nie; an ihre Stelle tritt auch kein anderer.
    /// </summary>
    internal static class LootService
    {
        // Abstand mehrerer Funde voneinander, damit man jeden einzeln sieht.
        private const float SpreadPx = 14f;

        // Klang und Pegel, wenn ein Cyberpsycho fällt.
        private const string PsychoDownSound = "mission_done";
        private const float PsychoDownLevel = 0.7f;

        /// <summary>Legt einen Fund hin; null, wenn sein Baustein noch nicht programmiert ist.</summary>
        /// <param name="item">Kennung aus items oder weapons oder ein Wert aus PickupKeys.</param>
        /// <param name="mod">Nur bei PickupKeys.Mod: welches Implantat.</param>
        public static Pickup Drop(FloorContext c, string item, Vec2 pos, int amount = 1, int priceCredits = 0, string mod = "")
        {
            if (!c.Blocks.CanAppear(c.Content, item) || mod.Length > 0 && !c.Blocks.CanOffer(c.Content.Mods[mod]))
            {
                return null;
            }

            pos = LootSpot.Near(c.Floor, pos);
            var pickup = new Pickup(c.Floor.NextId(), item)
            {
                Pos = pos,
                PrevPos = pos,
                Amount = amount,
                PriceCredits = priceCredits,
                Mod = mod
            };
            c.Floor.NewPickups.Add(pickup);
            c.Emit(new SimEvent(SimEventKind.LootDropped, 0, pickup.Id, pos, amount: amount, key: item));
            return pickup;
        }

        /// <summary>Beute einer toten Figur, einmal aus DeathSystem: Credits, feste Beute oder ein Wurf.</summary>
        public static void DropFrom(FloorContext c, Npc victim)
        {
            Vec2 beside = victim.Pos + Vec2.Down * SpreadPx;
            DropCredits(c, victim);
            if (victim.IsBoss)
            {
                LootRolls.DropMod(c, beside);
                LootRolls.DropItem(c, victim.Pos + Vec2.Right * SpreadPx);
                LootRolls.DropWeapon(c, victim.Pos - Vec2.Right * SpreadPx, c.Tuning.Loot.BossWeaponBonus);
                return;
            }

            if (victim.Origin.Role == SpawnRole.Psycho)
            {
                DropFromPsycho(c, beside);
            }

            string drops = victim.Origin.Drops;
            if (drops.Length > 0 && drops != PickupKeys.Credits)
            {
                LootRolls.DropFree(c, drops, victim.Pos + Vec2.Right * SpreadPx);
            }
            else if (IsFighter(victim))
            {
                RollFighter(c, victim, beside);
            }
        }

        /// <summary>
        /// Beute eines zerstörten oder geöffneten Props nach Def.Loot: je Eintrag ein Wurf, die Auswahl gleich wahrscheinlich.
        /// </summary>
        public static void DropFrom(FloorContext c, Prop prop)
        {
            for (int i = 0; i < prop.Def.Loot.Count; i++)
            {
                PropLootDef loot = prop.Def.Loot[i];
                if (loot.OnlyIfUnused && prop.State.IsUsed || !c.Loot.Chance(loot.Chance))
                {
                    continue;
                }

                string item = c.Loot.Pick(loot.Items);
                int amount = c.Loot.RangeInt(loot.AmountMin, loot.AmountMax + 1);
                Vec2 pos = prop.Pos + Vec2.Down * (SpreadPx * (i + 1));
                if (item == PickupKeys.Mod)
                {
                    LootRolls.DropMod(c, pos);
                }
                else
                {
                    LootRolls.DropFree(c, item, pos, amount);
                }
            }
        }

        private static void DropCredits(FloorContext c, Npc victim)
        {
            LootTuning tuning = c.Tuning.Loot;
            int min = victim.IsBoss ? victim.Boss.CreditsMin : victim.Enemy.CreditsMin;
            int max = victim.IsBoss ? victim.Boss.CreditsMax : victim.Enemy.CreditsMax;
            int credits = c.Loot.RangeInt(min, max + 1);

            // Der Aufschlag gleicht aus, dass es wenige Kämpfer gibt; für Passanten und Bosse gilt er nicht.
            credits = IsFighter(victim) ? (int)(credits * tuning.CreditsFactor) : credits;
            credits += victim.IsBoss ? tuning.BossCredits : victim.Origin.Role == SpawnRole.Psycho ? tuning.PsychoCredits : 0;
            if (credits > 0)
            {
                Drop(c, PickupKeys.Credits, victim.Pos, credits);
            }
        }

        // Dieselben Arten, die auch Elite sein können; Türsteher und Klone aus dem Tank wehren sich, sind aber keine Beute.
        private static bool IsFighter(Npc victim)
        {
            return !victim.IsBoss && victim.Enemy.CanBeElite;
        }

        private static void DropFromPsycho(FloorContext c, Vec2 pos)
        {
            LootTuning tuning = c.Tuning.Loot;
            c.Emit(new SimEvent(SimEventKind.Sound, pos: pos, amount: PsychoDownLevel, key: PsychoDownSound));
            if (c.Loot.Chance(tuning.PsychoModChance))
            {
                c.Notice(LootRolls.DropMod(c, pos) ? "notices.psycho_mod" : "notices.psycho_credits", importance: 2);
                return;
            }

            c.Notice("notices.psycho_burnt", importance: 2);
            Drop(c, PickupKeys.Credits, pos, tuning.PsychoCredits + tuning.PsychoCreditsPerFloor * c.Floor.Number);
            LootRolls.DropWeapon(c, pos + Vec2.Right * SpreadPx, tuning.PsychoWeaponBonus);
        }

        /// <summary>Genau ein Wurf je Kämpfer; seine Abschnitte sind Munition, Item, eigene Waffe und Zusätze der Elite.</summary>
        private static void RollFighter(FloorContext c, Npc victim, Vec2 pos)
        {
            LootTuning tuning = c.Tuning.Loot;
            float roll = c.Loot.NextFloat();
            float ammoChance = c.Floor.Number <= tuning.EarlyFloors ? tuning.AmmoChanceEarly : tuning.AmmoChance;
            float weaponChance = c.Floor.Number <= tuning.EarlyFloors ? tuning.WeaponChanceEarly : tuning.WeaponChance;
            WeaponDef weapon = c.Content.Weapons[victim.Enemy.Attack.Weapon];
            if (roll < ammoChance)
            {
                Drop(c, PickupKeys.Ammo, pos);
            }
            else if (roll < ammoChance + tuning.ItemChance)
            {
                LootRolls.DropItem(c, pos);
            }
            else if (roll < ammoChance + weaponChance && weapon.Tier > 0)
            {
                Drop(c, weapon.Id, pos);
            }
            else if (victim.IsElite && roll < tuning.EliteWeaponRoll)
            {
                LootRolls.DropWeapon(c, pos, 1);
            }
            else if (victim.IsElite && roll > tuning.EliteModRoll)
            {
                LootRolls.DropMod(c, pos);
            }
        }
    }
}
