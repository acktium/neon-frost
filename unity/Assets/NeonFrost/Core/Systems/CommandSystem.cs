using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Übernimmt die Eingaben und füllt die Puffer. Läuft auch während eines Trefferstopps, damit kein Druck verloren geht.
    /// </summary>
    internal static class CommandSystem
    {
        internal static void Step(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                PlayerInputState input = player.Input;
                input.Command = player.Brother == BrotherId.Big ? c.Input.First : c.Input.Second;
                if (player.IsDowned)
                {
                    Clear(input);
                }
                else
                {
                    Buffer(c.Tuning.Player, player, input);
                    if (player.IsHidden)
                    {
                        // Im Versteck zählt nur die Aktionstaste; sonst schösse er beim Aussteigen von selbst.
                        float interact = input.InteractBuffer;
                        Clear(input);
                        input.InteractBuffer = interact;
                    }
                }
            }
        }

        private static void Buffer(PlayerTuning tuning, Player player, PlayerInputState input)
        {
            float normal = tuning.BufferSeconds;
            WeaponSlot gun = player.Weapons.Active;
            if (input.IsPressed(Buttons.Fire))
            {
                float wait = MathF.Max(player.Weapons.FireCooldown, gun == null ? 0f : gun.ReloadLeft);
                float fresh = MathF.Min(tuning.FireBufferMaxSeconds,
                    MathF.Max(tuning.FireBufferMinSeconds, wait + tuning.FireBufferExtraSeconds));
                input.FireBuffer = MathF.Max(input.FireBuffer, fresh);
            }

            if (input.IsPressed(Buttons.Melee))
            {
                input.MeleeBuffer = MathF.Max(normal, player.Weapons.MeleeCooldown + tuning.BufferExtraSeconds);
            }

            if (input.IsPressed(Buttons.Dodge))
            {
                input.RollBuffer = MathF.Max(input.RollBuffer, WaitForRoll(tuning, player.Motion.RollCooldown));
            }

            if (input.IsPressed(Buttons.Ability))
            {
                input.AbilityBuffer = MathF.Max(input.AbilityBuffer, WaitForAbility(tuning, player.Ability.CooldownLeft));
            }

            input.ItemBuffer = input.IsPressed(Buttons.UseItem) ? normal : input.ItemBuffer;
            input.SwitchBuffer = input.IsPressed(Buttons.SwitchGun) ? normal : input.SwitchBuffer;
            input.InteractBuffer = input.IsPressed(Buttons.Interact) ? tuning.InteractBufferSeconds : input.InteractBuffer;
            input.ItemSteps += (input.IsPressed(Buttons.NextItem) ? 1 : 0) - (input.IsPressed(Buttons.PrevItem) ? 1 : 0);
        }

        /// <summary>
        /// Eine viel zu früh gedrückte Rolle verfällt: Wer lange danach plötzlich rollt, hat sie nicht mehr gewollt.
        /// </summary>
        private static float WaitForRoll(PlayerTuning tuning, float cooldown)
        {
            return cooldown > 0f
                ? MathUtil.Clamp(cooldown + tuning.BufferExtraSeconds, tuning.RollBufferMinSeconds, tuning.BufferSeconds)
                : tuning.BufferSeconds;
        }

        private static float WaitForAbility(PlayerTuning tuning, float cooldown)
        {
            return cooldown > 0f
                ? MathF.Min(tuning.AbilityBufferMaxSeconds, cooldown + tuning.BufferExtraSeconds)
                : tuning.BufferSeconds;
        }

        /// <summary>Am Boden wird nichts vorgemerkt, sonst schösse der Bruder beim Aufstehen von selbst.</summary>
        private static void Clear(PlayerInputState input)
        {
            input.FireBuffer = 0f;
            input.MeleeBuffer = 0f;
            input.RollBuffer = 0f;
            input.AbilityBuffer = 0f;
            input.ItemBuffer = 0f;
            input.SwitchBuffer = 0f;
            input.InteractBuffer = 0f;
            input.ItemSteps = 0;
        }
    }
}
