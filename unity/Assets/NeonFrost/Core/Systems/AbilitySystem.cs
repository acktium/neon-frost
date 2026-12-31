using System;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Items;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Setzt Klassenfähigkeit und Items ein und führt deren Uhren. Beide fragen erst Refusal: Was nichts bewirkte, verbraucht
    /// nichts und meldet nur den Grund. Läuft direkt nach den Waffen, damit ein Angriff die Tarnung im selben Schritt bricht.
    /// </summary>
    internal static class AbilitySystem
    {
        internal static void Step(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                StepClocks(c, player);
                StepCloak(c, player);
                Throwing.Step(c, player);
                c.Blocks.Ability(player.Class.Id)?.Step(c, player);
                SelectItem(c, player);
                TryAbility(c, player);
                TryItem(c, player);
            }

            PickupService.StepLoose(c);
        }

        private static void StepClocks(FloorContext c, Player player)
        {
            AbilityState ability = player.Ability;
            ability.JamLeft = MathF.Max(0f, ability.JamLeft - c.Dt);
            if (ability.CooldownLeft > 0f)
            {
                ability.CooldownLeft = MathF.Max(0f, ability.CooldownLeft - c.Dt * PlayerStats.Of(c, player, Stat.AbilityRecharge, 1f));
                if (ability.CooldownLeft <= 0f)
                {
                    c.Emit(new SimEvent(SimEventKind.AbilityReady, player.Id, pos: player.Pos));
                }
            }

            InventoryState inventory = player.Inventory;
            if (inventory.WineLeft > 0f)
            {
                inventory.WineLeft = MathF.Max(0f, inventory.WineLeft - c.Dt);
                inventory.WineDamageFactor = inventory.WineLeft > 0f ? inventory.WineDamageFactor : 1f;
                inventory.WineSwayRadians = inventory.WineLeft > 0f ? inventory.WineSwayRadians : 0f;
            }

            if (inventory.StimLeft > 0f)
            {
                inventory.StimLeft = MathF.Max(0f, inventory.StimLeft - c.Dt);
                inventory.StimSpeedFactor = inventory.StimLeft > 0f ? inventory.StimSpeedFactor : 1f;
                inventory.StimAbilityFactor = inventory.StimLeft > 0f ? inventory.StimAbilityFactor : 1f;
            }
        }

        /// <summary>Die Tarnung endet mit ihrer Zeit, beim Niedergang und beim ersten Schuss oder Schlag.</summary>
        private static void StepCloak(FloorContext c, Player player)
        {
            player.Ability.CloakLeft = MathF.Max(0f, player.Ability.CloakLeft - c.Dt);
            bool hasShot = player.Weapons.SecondsSinceShot <= 0f;
            bool hasSwung = player.Weapons.SwingLeft >= c.Tuning.Player.SwingSeconds;
            if (!player.Ability.IsCloaked || hasShot || hasSwung)
            {
                Cloaking.Break(c, player);
            }
        }

        private static void SelectItem(FloorContext c, Player player)
        {
            if (player.Input.ItemSteps != 0)
            {
                Pockets.Select(player, player.Input.ItemSteps);
                player.Input.ItemSteps = 0;
                if (player.Inventory.Current != null)
                {
                    c.Emit(new SimEvent(SimEventKind.ItemSelected, player.Id, pos: player.Pos, key: player.Inventory.Current.Item));
                }
            }
        }

        private static void TryAbility(FloorContext c, Player player)
        {
            Ability ability = c.Blocks.Ability(player.Class.Id);
            if (ability != null && player.Input.IsPressed(Buttons.Ability)
                && player.Ability.CooldownLeft > c.Tuning.Player.AbilityBufferMaxSeconds)
            {
                // So früh wird nichts vorgemerkt; ohne Antwort wirkte die Taste kaputt.
                player.Input.AbilityBuffer = 0f;
                Refuse(c, player, RefusalKeys.AbilityCooling);
                return;
            }

            if (ability == null || player.Input.AbilityBuffer <= 0f || player.Ability.CooldownLeft > 0f
                || !PlayerRules.Can(player, PlayerAction.Ability))
            {
                return;
            }

            player.Input.AbilityBuffer = 0f;
            string refusal = player.Ability.JamLeft > 0f ? RefusalKeys.AbilityJammed : ability.Refusal(c.Floor, player);
            if (refusal != null)
            {
                Refuse(c, player, refusal);
                return;
            }

            ability.Execute(c, player);
            player.Ability.CooldownTotal = PlayerStats.Of(c, player, Stat.AbilityCooldown, player.Class.AbilityCooldownSeconds);
            player.Ability.CooldownLeft = player.Ability.CooldownTotal;
        }

        private static void TryItem(FloorContext c, Player player)
        {
            ItemStack stack = player.Inventory.Current;
            if (player.Input.ItemBuffer <= 0f || !PlayerRules.Can(player, PlayerAction.Item))
            {
                return;
            }

            if (stack == null)
            {
                player.Input.ItemBuffer = 0f;
                Refuse(c, player, RefusalKeys.PocketsEmpty);
                return;
            }

            ItemUse use = c.Blocks.Item(stack.Item);
            if (use == null)
            {
                return;
            }

            player.Input.ItemBuffer = 0f;
            string refusal = use.Refusal(c.Floor, player);
            if (refusal != null)
            {
                Refuse(c, player, refusal);
                return;
            }

            use.Execute(c, player);
            Pockets.TryTake(player, stack.Item);
            c.Emit(new SimEvent(SimEventKind.ItemUsed, player.Id, pos: player.Pos, key: stack.Item));
        }

        private static void Refuse(FloorContext c, Player player, string key)
        {
            c.Emit(new SimEvent(SimEventKind.Refused, player.Id, pos: player.Pos, key: key));
        }
    }
}
