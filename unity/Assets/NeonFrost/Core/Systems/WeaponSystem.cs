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
    /// Löst die Waffen der Brüder aus: Feuerrate mit Restübertrag, Magazin, automatisches Nachladen, Wechsel, Schlag.
    /// Dazu Aufladen und Anlauf, Hitze, Sprunghieb, Bruch der Tarnung. Was in den Angriff einfließt, sammelt WeaponUse.
    /// Eine Waffe mit nur geplantem Verhalten löst nicht aus; das steht in FloorState.NotProgrammed.
    /// </summary>
    internal static class WeaponSystem
    {
        // Rundungsrest: Ohne ihn fiele eine Pause von genau sechs Schritten manchmal sieben Schritte lang aus.
        private const float CooldownTolerance = 1e-4f;

        internal static void Step(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                TrySwitch(c, player);
                Reload(c, player);
                TryShoot(c, player);
                SlowDownByCharge(c, player);
                TryMelee(c, player);
                CoolDown(c, player);

                // Wer nicht gleich wieder auslöst, spart keine Pause an.
                player.Weapons.FireCooldown = MathF.Max(0f, player.Weapons.FireCooldown);
                player.Weapons.MeleeCooldown = MathF.Max(0f, player.Weapons.MeleeCooldown);
            }
        }

        private static void TrySwitch(FloorContext c, Player player)
        {
            WeaponState weapons = player.Weapons;
            if (player.Input.SwitchBuffer > 0f && weapons.Guns.Count < 2)
            {
                player.Input.SwitchBuffer = 0f;
                c.Emit(new SimEvent(SimEventKind.Refused, player.Id, pos: player.Pos, key: Abilities.RefusalKeys.NoSecondGun));
            }
            else if (player.Input.SwitchBuffer > 0f && PlayerRules.Can(player, PlayerAction.SwitchWeapon))
            {
                Switch(c, player, (weapons.ActiveGun + 1) % weapons.Guns.Count);
            }
        }

        private static void Switch(FloorContext c, Player player, int index)
        {
            player.Input.SwitchBuffer = 0f;
            player.Input.FireBuffer = 0f;
            player.Weapons.ActiveGun = index;
            player.Weapons.Charge = 0f;
            c.Emit(new SimEvent(SimEventKind.WeaponSwitched, player.Id, pos: player.Pos, key: player.Weapons.Active.Def.Id));
        }

        private static void Reload(FloorContext c, Player player)
        {
            WeaponSlot gun = player.Weapons.Active;
            if (gun == null || gun.Magazine >= gun.Def.MagazineSize && !gun.IsReloading)
            {
                return;
            }

            PlayerTuning tuning = c.Tuning.Player;
            if (gun.ReloadTotal > 0f)
            {
                if (gun.ReloadLeft <= 0f)
                {
                    FinishReload(c, player, gun);
                }

                return;
            }

            bool isEmpty = gun.Magazine == 0;
            bool isAsked = player.Input.IsPressed(Buttons.Reload);
            if (gun.HasReserve && (isEmpty || isAsked || player.Weapons.SecondsSinceShot >= tuning.AutoReloadDelaySeconds))
            {
                gun.ReloadTotal = gun.Def.ReloadSeconds * (isEmpty ? 1f : tuning.PartialReloadFactor);
                gun.ReloadLeft = gun.ReloadTotal;
                c.Emit(new SimEvent(SimEventKind.ReloadStarted, player.Id, pos: player.Pos, amount: gun.ReloadTotal, key: gun.Def.Id));
            }
        }

        private static void FinishReload(FloorContext c, Player player, WeaponSlot gun)
        {
            int missing = gun.Def.MagazineSize - gun.Magazine;
            int added = gun.Def.HasEndlessAmmo ? missing : System.Math.Min(missing, gun.Reserve);
            gun.Magazine += added;
            gun.Reserve -= gun.Def.HasEndlessAmmo ? 0 : added;
            gun.ReloadLeft = 0f;
            gun.ReloadTotal = 0f;
            c.Emit(new SimEvent(SimEventKind.ReloadFinished, player.Id, pos: player.Pos, key: gun.Def.Id));
        }

        private static void TryShoot(FloorContext c, Player player)
        {
            WeaponState weapons = player.Weapons;
            WeaponSlot gun = weapons.Active;
            Attack attack = gun == null ? null : c.Blocks.Weapon(gun.Def.Id).Attack;
            if (attack == null)
            {
                return;
            }

            if (player.Input.IsPressed(Buttons.Fire) || !player.Input.IsHeld(Buttons.Fire))
            {
                weapons.NeedsNewPress = false;
            }

            bool wants = (player.Input.IsHeld(Buttons.Fire) || player.Input.FireBuffer > 0f) && !weapons.NeedsNewPress
                && weapons.JamLeft <= 0f && PlayerRules.Can(player, PlayerAction.Shoot);
            if (!wants)
            {
                weapons.Charge = MathF.Max(0f, weapons.Charge - c.Dt * c.Tuning.Player.ChargeLossFactor);
                return;
            }

            if (gun.Magazine == 0)
            {
                ClickEmpty(c, player, gun);
                return;
            }

            if (IsCharged(c, weapons, attack) && weapons.FireCooldown <= CooldownTolerance)
            {
                Shoot(c, player, gun, attack);
            }
        }

        /// <summary>Lädt weiter auf und sagt, ob es reicht. Waffen, die jeden Schuss aufladen, beginnen erst nach der Pause.</summary>
        private static bool IsCharged(FloorContext c, WeaponState weapons, Attack attack)
        {
            if (attack.ChargeSeconds <= 0f)
            {
                return true;
            }

            // Endete die Pause mitten im Schritt, zählt nur dessen Rest.
            float seconds = attack.ChargesEveryShot ? MathUtil.Clamp(-weapons.FireCooldown, 0f, c.Dt) : c.Dt;
            weapons.Charge = MathF.Min(attack.ChargeSeconds, weapons.Charge + seconds);
            return weapons.Charge >= attack.ChargeSeconds - CooldownTolerance;
        }

        private static void Shoot(FloorContext c, Player player, WeaponSlot gun, Attack attack)
        {
            // Ein Schuss aus dem angebrochenen Magazin bricht das Nachladen ab.
            gun.ReloadLeft = 0f;
            gun.ReloadTotal = 0f;
            float freeShot = PlayerStats.Of(c, player, Stat.FreeShotChance, 0f);
            if (freeShot <= 0f || !c.Combat.Chance(freeShot))
            {
                gun.Magazine--;
            }

            WeaponState weapons = player.Weapons;
            player.Input.FireBuffer = 0f;
            weapons.SecondsSinceShot = 0f;
            weapons.FireCooldown += 1f / gun.Def.AttacksPerSecond;
            if (attack.ChargesEveryShot)
            {
                // Die eingetragene Rate ist die wirkliche: Das Aufladen steckt schon in ihr.
                weapons.FireCooldown = MathF.Max(0f, weapons.FireCooldown - attack.ChargeSeconds);
                weapons.Charge = 0f;
            }

            attack.Execute(c, WeaponUse.Create(c, player, gun.Def, HitFlags.None));
            WeaponUse.PushSelf(c, player, -player.Facing, gun.Def.RecoilPxPerSecond);
            NoiseService.Make(c, player.Pos, gun.Def.NoiseRadiusPx, player.Id, cause: NoiseCause.Shot);
            player.Motion.CoverRevealLeft = c.Tuning.Stealth.CoverRevealSeconds;
            WeaponUse.BreakCloak(c, player);
        }

        /// <summary>Leer und nichts zum Nachladen: Es klickt, und die andere Waffe kommt in die Hand, wenn sie noch schießt.</summary>
        private static void ClickEmpty(FloorContext c, Player player, WeaponSlot gun)
        {
            WeaponState weapons = player.Weapons;
            if (gun.HasReserve || player.Input.FireBuffer <= 0f || weapons.EmptyClickLeft > 0f)
            {
                return;
            }

            player.Input.FireBuffer = 0f;
            weapons.EmptyClickLeft = c.Tuning.Player.EmptyClickGapSeconds;
            c.Emit(new SimEvent(SimEventKind.EmptyClick, player.Id, pos: player.Pos, key: gun.Def.Id));
            for (int i = 0; i < weapons.Guns.Count; i++)
            {
                if (weapons.Guns[i].Magazine > 0 || weapons.Guns[i].HasReserve)
                {
                    Switch(c, player, i);
                    weapons.NeedsNewPress = true;
                    return;
                }
            }
        }

        private static void SlowDownByCharge(FloorContext c, Player player)
        {
            WeaponState weapons = player.Weapons;
            Attack attack = weapons.Active == null ? null : c.Blocks.Weapon(weapons.Active.Def.Id).Attack;
            player.Motion.WeaponSpeedFactor = attack != null && weapons.Charge > c.Tuning.Player.ChargeSlowAfterSeconds
                ? attack.ChargeSpeedFactor
                : 1f;
        }

        private static void TryMelee(FloorContext c, Player player)
        {
            WeaponState weapons = player.Weapons;
            bool wants = player.Input.IsHeld(Buttons.Melee) || player.Input.MeleeBuffer > 0f;
            if (!wants || weapons.MeleeCooldown > CooldownTolerance || !PlayerRules.Can(player, PlayerAction.Melee))
            {
                return;
            }

            // Mit überhitzter Säge schlägt der Bruder mit den Fäusten weiter.
            WeaponDef weapon = weapons.HeatLock > 0f ? c.Content.Weapons[c.Tuning.Player.UnarmedWeapon] : weapons.Melee;
            Attack attack = c.Blocks.Weapon(weapon.Id).Attack;
            if (attack == null)
            {
                return;
            }

            player.Input.MeleeBuffer = 0f;
            bool isTool = attack.HeatSeconds > 0f || WeaponTiles.BreachOf(c, weapon) > 0f;
            if (!isTool && player.Motion.LeapWindow <= 0f && PlayerTakedown.TryStart(c, player))
            {
                return;
            }

            weapons.MeleeCooldown += 1f / weapon.AttacksPerSecond;
            weapons.SwingLeft = c.Tuning.Player.SwingSeconds;
            HitFlags flags = player.Motion.LeapWindow > 0f ? HitFlags.Leap : HitFlags.None;
            attack.Execute(c, WeaponUse.Create(c, player, weapon, flags));
            if (flags == HitFlags.Leap)
            {
                Leap(c, player);
            }

            HeatUp(weapons, weapon, attack);
            player.Motion.CoverRevealLeft = c.Tuning.Stealth.CoverRevealSeconds;
            if (weapon.NoiseRadiusPx > c.Tuning.Player.QuietMeleeNoisePx)
            {
                NoiseService.Make(c, player.Pos, weapon.NoiseRadiusPx, player.Id);
            }

            WeaponUse.BreakCloak(c, player);
        }

        /// <summary>Der Schlag aus der Rolle trägt nach vorn und schützt kurz; er beendet die Rolle.</summary>
        private static void Leap(FloorContext c, Player player)
        {
            PlayerTuning tuning = c.Tuning.Player;
            player.Motion.LeapWindow = 0f;
            player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, tuning.LeapInvulnerableSeconds);
            PlayerModes.Enter(player, PlayerMode.Leaping, tuning.LeapInvulnerableSeconds);
            WeaponUse.PushSelf(c, player, player.Facing, tuning.LeapSpeedPxPerSecond);
        }

        private static void HeatUp(WeaponState weapons, WeaponDef weapon, Attack attack)
        {
            if (attack.HeatSeconds <= 0f)
            {
                return;
            }

            weapons.Heat += 1f / weapon.AttacksPerSecond;
            if (weapons.Heat >= attack.HeatSeconds - CooldownTolerance)
            {
                weapons.Heat = attack.HeatSeconds;
                weapons.HeatLock = attack.HeatLockSeconds;
            }
        }

        private static void CoolDown(FloorContext c, Player player)
        {
            WeaponState weapons = player.Weapons;
            if (weapons.Heat <= 0f || weapons.HeatLock > 0f)
            {
                return;
            }

            Attack attack = c.Blocks.Weapon(weapons.Melee.Id).Attack;
            bool isLockOver = attack == null || attack.HeatSeconds <= 0f || weapons.Heat >= attack.HeatSeconds;
            if (isLockOver)
            {
                weapons.Heat = 0f;
            }
            else if (!player.Input.IsHeld(Buttons.Melee))
            {
                weapons.Heat = MathF.Max(0f, weapons.Heat - attack.HeatCoolPerSecond * c.Dt);
            }
        }
    }
}
