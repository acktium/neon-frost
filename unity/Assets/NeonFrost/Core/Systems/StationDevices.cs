using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Items;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Regeln der Geräte: Automat, Geldautomat, Terminal, Mainframe, Tresor, Glücksautomat und Weihnachtsbaum. Verstecke und
    /// Lichtschalter haben eigene Handlungen (HideoutInteraction, LampInteraction); hier finden sie nie ein Ziel.
    /// </summary>
    internal static class StationDevices
    {
        // So oft je Haltezeit ist das Knacken eines Tresors zu hören.
        private const int NoisesPerHold = 5;

        /// <summary>Was das Ding diesem Bruder jetzt anbietet. Reine Lesefunktion.</summary>
        public static bool TryOffer(FloorContext c, Player player, Prop prop, out ServiceOffer offer)
        {
            PropInteractionDef def = prop.Def.Interaction;
            float seconds = HoldSecondsOf(c, player, prop);
            switch (def.Kind)
            {
                case PropInteractionKind.Vending:
                    offer = new ServiceOffer("stations.vending", def.PriceCredits);
                    return prop.State.OffLeft <= 0f;
                case PropInteractionKind.Atm:
                    offer = new ServiceOffer(seconds < def.HoldSeconds ? "stations.atm_hack" : "stations.atm_break", 0, seconds);
                    return true;
                case PropInteractionKind.Terminal:
                    offer = new ServiceOffer(seconds < def.HoldSeconds ? "stations.terminal_hack" : "stations.terminal", 0, seconds);
                    return prop.State.OffLeft <= 0f;
                case PropInteractionKind.Mainframe:
                    offer = new ServiceOffer("stations.mainframe", 0, seconds);
                    return true;
                case PropInteractionKind.Safe:
                    offer = new ServiceOffer(HasKey(player) ? "stations.safe_key"
                        : seconds < def.HoldSeconds ? "stations.safe_hack" : "stations.safe_crack", 0, seconds);
                    return true;
                case PropInteractionKind.ChristmasTree:
                    offer = prop.State.IsUsed ? StationBlessing.Offer(c) : new ServiceOffer("stations.tree");
                    return true;
                case PropInteractionKind.Slot:
                    offer = StationSlot.Offer(c);
                    return prop.State.OffLeft <= 0f;
                default:
                    offer = default;
                    return false;
            }
        }

        /// <summary>In jedem Schritt des Haltens: Ein Tresor ist beim Knacken zu hören.</summary>
        public static void Hold(FloorContext c, Player player, Prop prop)
        {
            PropInteractionDef def = prop.Def.Interaction;
            if (def.Kind != PropInteractionKind.Safe || player.Interaction.NeededSeconds < def.HoldSeconds)
            {
                return;
            }

            float gap = def.HoldSeconds / NoisesPerHold;
            float held = player.Interaction.HeldSeconds;
            if ((int)(held / gap) != (int)((held + c.Dt) / gap))
            {
                NoiseService.Make(c, prop.Pos, def.NoiseRadiusPx, player.Id);
            }
        }

        /// <summary>Druck oder volle Haltezeit.</summary>
        public static void Use(FloorContext c, Player player, Prop prop, int price)
        {
            PropInteractionDef def = prop.Def.Interaction;
            bool isHacked = HoldSecondsOf(c, player, prop) < def.HoldSeconds;
            if (price > 0 && !CreditService.TrySpend(c, price, player))
            {
                return;
            }

            prop.State.UseCount++;
            if (def.Kind != PropInteractionKind.Safe)
            {
                // Den Tresor meldet PropActions, denn er springt auch unter Treffern auf.
                c.Emit(new SimEvent(SimEventKind.PropUsed, player.Id, prop.Id, prop.Pos, key: prop.Def.Id));
            }

            switch (def.Kind)
            {
                case PropInteractionKind.Vending:
                    Vend(c, prop);
                    break;
                case PropInteractionKind.Atm:
                    RobAtm(c, player, prop, isHacked);
                    break;
                case PropInteractionKind.Terminal:
                    UseTerminal(c, player, prop, isHacked);
                    break;
                case PropInteractionKind.Mainframe:
                    prop.State.IsUsed = true;
                    if (def.RaisesAlarm)
                    {
                        AlarmService.Raise(c, prop.Pos, player.Id);
                    }

                    break;
                case PropInteractionKind.Safe:
                    // Erst jetzt entscheidet sich, ob die Karte gebraucht wurde: Ein Hacker spart sie nicht auf, sie geht schneller.
                    bool hasKey = Pockets.TryTake(player, PickupKeys.Keycard);
                    PropActions.OpenSafe(c, prop, player.Id);
                    if (!hasKey && !isHacked)
                    {
                        AlarmService.Raise(c, prop.Pos, player.Id);
                    }

                    break;
                case PropInteractionKind.Slot:
                    StationSlot.Play(c, player, prop);
                    break;
                case PropInteractionKind.ChristmasTree when prop.State.IsUsed:
                    StationBlessing.Bless(c);
                    break;
                case PropInteractionKind.ChristmasTree:
                    prop.State.IsUsed = true;
                    HealAll(c, prop);
                    StationGifts.DropUnderTree(c, prop);
                    break;
            }
        }

        private static float HoldSecondsOf(FloorContext c, Player player, Prop prop)
        {
            PropInteractionDef def = prop.Def.Interaction;
            switch (def.Kind)
            {
                case PropInteractionKind.Mainframe:
                    return PlayerStats.Of(c, player, Stat.MainframeHackSeconds, def.HoldSeconds);
                case PropInteractionKind.Safe:
                    return HasKey(player) ? 0f : PlayerStats.Of(c, player, Stat.MachineHackSeconds, def.HoldSeconds);
                case PropInteractionKind.Atm:
                case PropInteractionKind.Terminal:
                    return PlayerStats.Of(c, player, Stat.MachineHackSeconds, def.HoldSeconds);
                default:
                    return def.HoldSeconds;
            }
        }

        private static bool HasKey(Player player)
        {
            return player.Inventory.CountOf(PickupKeys.Keycard) > 0;
        }

        private static void Vend(FloorContext c, Prop prop)
        {
            ItemDef item = LootRolls.PickItem(c, c.Loot, forVending: true);
            LootService.Drop(c, item == null ? PickupKeys.Ammo : item.Id, prop.Pos + new Vec2(0f, prop.Body.Height));
            prop.State.IsUsed = c.Loot.Chance(prop.Def.Interaction.EmptyChance);
        }

        private static void RobAtm(FloorContext c, Player player, Prop prop, bool isHacked)
        {
            PropInteractionDef def = prop.Def.Interaction;
            prop.State.IsUsed = true;
            CreditService.Earn(c, isHacked ? def.HackerCredits : def.CreditsMin, player);
            if (def.IsCrime && !isHacked)
            {
                WantedService.ReportCrime(c, AlarmCrimes.Theft, player.Id, 0, prop.Pos);
            }
        }

        private static void UseTerminal(FloorContext c, Player player, Prop prop, bool isHacked)
        {
            PropInteractionDef def = prop.Def.Interaction;
            EconomyTuning economy = c.Tuning.Economy;
            prop.State.IsUsed = true;
            SecretRoomService.TryReveal(c);
            CreditService.Earn(c, c.Loot.RangeInt(def.CreditsMin, def.CreditsMax + 1), player);
            foreach (Prop device in c.Floor.PropList)
            {
                bool isDevice = device.Def.Camera != null || device.Def.Turret != null;
                if (!isDevice || device.IsDestroyed || !isHacked && Vec2.Distance(device.Pos, prop.Pos) > economy.TerminalRadiusPx)
                {
                    continue;
                }

                device.State.OffLeft = MathF.Max(device.State.OffLeft, economy.TerminalOffSeconds);
                AttackDirector.CancelAll(c, device.Id);
                device.State.Plan = null;
                c.Emit(new SimEvent(SimEventKind.DeviceChanged, player.Id, device.Id, device.Pos, amount: economy.TerminalOffSeconds));
            }
        }

        private static void HealAll(FloorContext c, Prop prop)
        {
            foreach (Player brother in c.Floor.PlayerList)
            {
                HealService.Heal(c, brother, c.Tuning.Loot.TreeHealth, prop.Id);
            }
        }
    }
}
