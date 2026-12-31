using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Der einzige Weg, Leben oder Schild zu geben. Gibt zurück, was wirklich ankam.</summary>
    internal static class HealService
    {
        /// <summary>Heilt eine stehende Figur bis zu ihrem höchsten Leben.</summary>
        public static float Heal(FloorContext c, Actor target, float amount, int sourceId = 0)
        {
            if (!target.IsStanding)
            {
                return 0f;
            }

            float gained = MathF.Min(amount, target.MaxHealth - target.Health);
            if (gained <= 0f)
            {
                return 0f;
            }

            target.Health += gained;
            c.Emit(new SimEvent(SimEventKind.Healed, sourceId, target.Id, target.Pos, amount: gained));
            return gained;
        }

        /// <summary>Gibt Schild, bis highest erreicht ist; mehr vorhandenen Schild nimmt es nicht weg.</summary>
        public static float AddShield(FloorContext c, Actor target, float amount, float highest, int sourceId = 0)
        {
            float gained = target.IsStanding ? MathF.Min(amount, highest - target.Shield) : 0f;
            if (gained <= 0f)
            {
                return 0f;
            }

            target.Shield += gained;
            c.Emit(new SimEvent(SimEventKind.Healed, sourceId, target.Id, target.Pos, amount2: gained));
            return gained;
        }

        /// <summary>Legt das höchste Leben neu fest; das Leben wird nur gekappt, nie erhöht.</summary>
        public static void SetMaxHealth(Actor target, float maxHealth)
        {
            target.MaxHealth = maxHealth;
            target.Health = MathF.Min(target.Health, maxHealth);
        }

        /// <summary>Anfangswerte beim Erzeugen einer Figur oder beim Wiederaufbau zu Beginn einer Ebene; ohne Ereignis.</summary>
        public static void Initialize(Actor target, float health, float maxHealth, float shield = 0f, float maxShield = 0f)
        {
            target.MaxHealth = maxHealth;
            target.Health = MathF.Min(health, maxHealth);
            target.Shield = shield;
            target.MaxShield = maxShield;
        }

        /// <param name="way">Wie es geschah: revive, chip, cloud oder second.</param>
        /// <param name="invulnerableSeconds">Schutzzeit danach.</param>
        public static void Revive(FloorContext c, Player player, float healthFraction, float invulnerableSeconds, int helperId, string way)
        {
            player.Health = MathF.Max(1f, player.MaxHealth * healthFraction);
            player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, invulnerableSeconds);
            player.Revive.DownSeconds = 0f;
            player.Revive.HelperId = 0;

            // Ein Implantat rettet auch Betäubte und Eingefrorene; ihr Zustand darf den neuen Modus nicht überdauern.
            StatusService.End(c, player, StatusKind.Stunned);
            StatusService.End(c, player, StatusKind.Frozen);
            StatusService.End(c, player, StatusKind.Asleep);
            PlayerModes.Enter(player, PlayerMode.Free, 0f);
            c.Emit(new SimEvent(SimEventKind.Revived, helperId, player.Id, player.Pos, amount: player.Health, key: way));
        }

        /// <summary>Setzt Leben im Gepäck eines Bruders, ohne Schild: Rückfall, der beim Verlassen verrechnet wird.</summary>
        public static void InitializeLoadout(BrotherLoadout loadout, float health)
        {
            loadout.Health = health;
            loadout.Shield = 0f;
        }

        // Ein Implantat vom Rastplatz heilt und schützt, bevor es wieder eine Figur gibt.
        /// <summary>Gibt dem Gepäck zwischen den Ebenen Leben und mindestens so viel Schild; Restore kappt auf das Höchste.</summary>
        public static void AddToLoadout(BrotherLoadout loadout, float health, float lowestShield)
        {
            loadout.Health += health;
            loadout.Shield = MathF.Max(loadout.Shield, lowestShield);
        }
    }
}
