using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Überträgt alles, was ein Bruder von Ebene zu Ebene mitnimmt, zwischen Player und BrotherLoadout. Nur hier: Wer ein
    /// mitgenommenes Feld ergänzt, ergänzt Restore, Store und SaveCodec.
    /// </summary>
    internal static class LoadoutService
    {
        /// <summary>Gepäck eines Bruders zu Beginn des Laufs: volle Gesundheit und Ausrüstung der Klasse.</summary>
        public static BrotherLoadout CreateStart(ContentDb content, BrotherId brother, string classId)
        {
            ClassDef classDef = content.Classes[classId];
            var loadout = new BrotherLoadout(brother, classId) { Health = classDef.Health, Melee = classDef.Melee };
            foreach (string gun in classDef.Guns)
            {
                WeaponDef def = content.Weapons[gun];
                loadout.GunList.Add(new LoadoutGun(gun, def.MagazineSize, def.FullReserve));
            }

            foreach (string item in classDef.Items)
            {
                AddItem(loadout.ItemList, item, 1);
            }

            return loadout;
        }

        /// <summary>Stellt den Bruder am Startpunkt der Ebene auf. Zustände, Abklingzeiten und Schutzzeit beginnen neu.</summary>
        public static Player Restore(FloorContext c, BrotherLoadout loadout, Vec2 pos)
        {
            PlayerTuning tuning = c.Tuning.Player;
            ClassDef classDef = c.Content.Classes[loadout.Class];
            var player = new Player(c.Floor.NextId(), loadout.Brother, classDef)
            {
                Radius = tuning.RadiusPx,
                Body = BodyKind.Flesh,
                Faction = Faction.Civil,
                InvulnerableLeft = tuning.FloorStartInvulnerableSeconds
            };
            MotionService.Teleport(player, pos);
            HealService.Initialize(player, classDef.Health, classDef.Health);
            PassiveService.Install(c, player, classDef.Id, classDef.Name, classDef.Passives, isNew: false);
            foreach (string mod in loadout.Mods)
            {
                PassiveService.InstallMod(c, player, c.Content.Mods[mod], isNew: false);
            }

            float health = System.MathF.Max(loadout.Health, player.MaxHealth * tuning.FloorStartHealthFraction);
            HealService.Initialize(player, health, player.MaxHealth, loadout.Shield, player.MaxShield);
            RestoreWeapons(c, player, loadout);
            foreach (ItemStack stack in loadout.Items)
            {
                player.Inventory.ItemList.Add(new ItemStack(stack.Item, stack.Count));
            }

            player.Inventory.Selected = loadout.SelectedItem;
            player.Ability.HackProgram = loadout.HackProgram;
            player.Inventory.CollectedCredits = loadout.CollectedCredits;
            c.Floor.PlayerList.Add(player);
            return player;
        }

        /// <summary>Packt am Ende der Ebene alles ein, was der Bruder jetzt hat.</summary>
        public static BrotherLoadout Store(Player player)
        {
            var loadout = new BrotherLoadout(player.Brother, player.Class.Id)
            {
                Health = player.Health,
                Shield = player.Shield,
                ActiveGun = player.Weapons.ActiveGun,
                Melee = player.Weapons.Melee.Id,
                SelectedItem = player.Inventory.Selected,
                HackProgram = player.Ability.HackProgram,
                CollectedCredits = player.Inventory.CollectedCredits
            };
            foreach (WeaponSlot gun in player.Weapons.Guns)
            {
                loadout.GunList.Add(new LoadoutGun(gun.Def.Id, gun.Magazine, gun.Reserve));
            }

            foreach (ItemStack stack in player.Inventory.Items)
            {
                loadout.ItemList.Add(new ItemStack(stack.Item, stack.Count));
            }

            loadout.ModList.AddRange(player.Mods.Mods);
            return loadout;
        }

        /// <summary>
        /// Legt ein Implantat ins Gepäck, zwischen den Ebenen. Was es sofort heilt, kommt gleich dazu; den Rest baut Restore auf.
        /// Falsch, wenn der Bruder es schon hat.
        /// </summary>
        public static bool AddMod(ContentDb content, BrotherLoadout loadout, string mod)
        {
            if (loadout.ModList.Contains(mod))
            {
                return false;
            }

            loadout.ModList.Add(mod);
            foreach (BlockSpec spec in content.Mods[mod].Passives)
            {
                HealService.AddToLoadout(loadout, spec.NumberOr("healNow", 0f), spec.NumberOr("shield", 0f));
            }

            return true;
        }

        /// <summary>Legt Items auf den passenden Stapel oder beginnt einen neuen.</summary>
        public static void AddItem(List<ItemStack> stacks, string item, int count)
        {
            foreach (ItemStack stack in stacks)
            {
                if (stack.Item == item)
                {
                    stack.Count += count;
                    return;
                }
            }

            stacks.Add(new ItemStack(item, count));
        }

        private static void RestoreWeapons(FloorContext c, Player player, BrotherLoadout loadout)
        {
            player.Weapons.Melee = c.Content.Weapons[loadout.Melee];
            NoteIfPlanned(c, player.Weapons.Melee);
            foreach (LoadoutGun gun in loadout.Guns)
            {
                var slot = new WeaponSlot(c.Content.Weapons[gun.Weapon]) { Magazine = gun.Magazine, Reserve = gun.Reserve };
                player.Weapons.GunList.Add(slot);
                NoteIfPlanned(c, slot.Def);
            }

            player.Weapons.ActiveGun = loadout.ActiveGun;
        }

        private static void NoteIfPlanned(FloorContext c, WeaponDef weapon)
        {
            if (c.Blocks.Weapon(weapon.Id).Attack == null)
            {
                NotProgrammed.Add(c.Floor, weapon.Id, weapon.Behavior);
            }
        }
    }
}
