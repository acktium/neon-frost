using NeonFrost.Core.Abilities;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Items;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Api
{
    /// <summary>Beschreibt für die Anzeige, was die Aktionstaste eines Bruders jetzt tun würde.</summary>
    public readonly struct InteractionPreview
    {
        /// <summary>Kennung des Ziels; 0 heißt: Die Taste tut nichts.</summary>
        public readonly int TargetId;

        public readonly Vec2 Pos;

        /// <summary>Haltezeit in Sekunden; 0 heißt: ein Druck genügt.</summary>
        public readonly float Seconds;

        public readonly int PriceCredits;

        /// <summary>Textschlüssel der Beschriftung; leer ohne.</summary>
        public readonly string TextKey;

        /// <summary>Textschlüssel des Hinderungsgrundes; leer, wenn es geht.</summary>
        public readonly string Refusal;

        /// <summary>Zahlen für die Erklärzeile, {n} und {m}; 0, wenn der Text keine braucht.</summary>
        public readonly int Count;

        public readonly int Reward;

        internal InteractionPreview(in InteractionTarget target)
        {
            TargetId = target.Id;
            Pos = target.Pos;
            Seconds = target.Seconds;
            PriceCredits = target.PriceCredits;
            TextKey = target.TextKey ?? "";
            Refusal = target.Refusal ?? "";
            Count = target.Count;
            Reward = target.Reward;
        }
    }

    /// <summary>
    /// Beantwortet Fragen für HUD, Bot und Menüs mit denselben Funktionen, die auch die Ausführung benutzt.
    /// Nichts hier würfelt oder ändert etwas; ein Test vergleicht die Prüfsumme vorher und nachher.
    /// Alle Funktionen brauchen eine Ebene (GameSession.Floor nicht null).
    /// </summary>
    public static class Preview
    {
        /// <summary>Was die Aktionstaste jetzt täte; TargetId 0, wenn nichts in Reichweite ist oder der Modus es verbietet.</summary>
        public static InteractionPreview Interaction(GameSession session, Player player)
        {
            bool isFound = PlayerRules.Can(player, PlayerAction.Interact);
            InteractionTarget target = default;
            isFound = isFound && InteractionList.TryFind(session.Context, player, out target);
            return isFound ? new InteractionPreview(target) : new InteractionPreview(default);
        }

        /// <summary>Erlaubt der Modus diese Handlung?</summary>
        public static bool Can(Player player, PlayerAction action)
        {
            return PlayerRules.Can(player, action);
        }

        /// <summary>Fortschritt des Nachladens 0 bis 1; 1, wenn die Waffe nicht lädt.</summary>
        public static float ReloadFraction(Player player)
        {
            WeaponSlot gun = player.Weapons.Active;
            return gun == null || !gun.IsReloading ? 1f : MathUtil.Clamp01(1f - gun.ReloadLeft / gun.ReloadTotal);
        }

        /// <summary>Ladestand der Rolle 0 bis 1; 1 heißt bereit.</summary>
        public static float RollFraction(Player player)
        {
            return Fraction(player.Motion.RollCooldown, player.Motion.RollCooldownTotal);
        }

        /// <summary>Ladestand der Fähigkeit 0 bis 1; 1 heißt bereit.</summary>
        public static float AbilityFraction(Player player)
        {
            return Fraction(player.Ability.CooldownLeft, player.Ability.CooldownTotal);
        }

        /// <summary>Warum die Fähigkeit jetzt nichts bewirkte, als Textschlüssel; null heißt: Sie wirkte.</summary>
        public static string AbilityRefusal(GameSession session, Player player)
        {
            Ability ability = session.Context.Blocks.Ability(player.Class.Id);
            return ability == null ? "" : ability.Refusal(session.Floor, player);
        }

        /// <summary>Warum das gewählte Item jetzt nichts bewirkte, als Textschlüssel; null heißt: Es wirkte.</summary>
        public static string ItemRefusal(GameSession session, Player player)
        {
            ItemStack stack = player.Inventory.Current;
            ItemUse use = stack == null ? null : session.Context.Blocks.Item(stack.Item);
            return use == null ? "" : use.Refusal(session.Floor, player);
        }

        // Laden und Anzeige sollen den Schaden zeigen, den der Bruder wirklich macht.
        /// <summary>Schaden je Angriff mit dieser Waffe samt Boni des Bruders, Krit gemittelt.</summary>
        public static float DamagePerAttack(GameSession session, Player player, WeaponDef weapon)
        {
            return DamagePreview.PerAttack(session.Floor, session.Context.Tuning, player, weapon);
        }

        /// <summary>Schaden je Sekunde samt Nachladen mit allen Boni des Bruders, Krit gemittelt.</summary>
        public static float DamagePerSecond(GameSession session, Player player, WeaponDef weapon)
        {
            return DamagePreview.PerSecond(session.Floor, session.Context.Tuning, player, weapon);
        }

        // Das Lagerfeuer soll genau den Preis zeigen, den RestService verlangt.
        /// <summary>Was der Klon-Chip am Lagerfeuer kostet, in Credits.</summary>
        public static int ChipPriceAtRest(GameSession session)
        {
            return Run.Prices.OfChipAtRest(session.Content.Tuning.Economy, session.Run);
        }

        /// <summary>Was es kostet, den Lauf jetzt zu verlassen; das Menü sagt genau das, bevor jemand bestätigt.</summary>
        public static LeaveCost LeaveCostOf(GameSession session)
        {
            return session.Phase == SessionPhase.Floor
                ? Run.Checkpoint.CostOf(session.Content, session.Run, session.Floor) : LeaveCost.Nothing;
        }

        /// <summary>Was ein Fund jetzt kostet, in Credits.</summary>
        public static int PriceOf(GameSession session, Pickup pickup)
        {
            return CreditService.PriceOf(session.Floor, pickup);
        }

        /// <summary>Greift diese Figur die Brüder an, sobald sie sie sieht?</summary>
        public static bool IsHostile(GameSession session, Npc npc)
        {
            return FactionRules.IsHostileToBrothers(session.Context, npc);
        }

        /// <summary>
        /// Spürt dieser Bruder die Figur durch die Wand (Netzläufer)? Nur stehende Feinde im Rechteck seiner Dauerwirkung, zu denen
        /// er keine freie Sicht hat. Gezeichnet wird das nur in Ansichten, die diesem Bruder gehören oder beide zeigen.
        /// </summary>
        public static bool SensesThroughWall(GameSession session, Player player, Npc npc)
        {
            return EnemySight.SensesThroughWall(session.Context, player, npc);
        }

        /// <summary>Rechenweg des Lauftempos: "297 = 265 × 1,12 (Reflexbeine)".</summary>
        public static string ExplainSpeed(GameSession session, Player player)
        {
            StatSheet sheet = new StatSheet().Start(Stat.MoveSpeed, player.Class.SpeedPxPerSecond);
            return PlayerStats.Fill(sheet, session.Floor, session.Context.Tuning, player).Explain();
        }

        private static float Fraction(float left, float total)
        {
            return total > 0f ? MathUtil.Clamp01(1f - left / total) : 1f;
        }
    }
}
