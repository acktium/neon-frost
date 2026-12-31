using System;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>Glühwein: heilt, taut auf und macht stark, aber das Zielen schwankt.</summary>
    internal sealed class MulledWine : ItemUse
    {
        private readonly float health;
        private readonly float seconds;
        private readonly float minGainSeconds;
        private readonly float damageFactor;
        private readonly float aimSwayRadians;

        public MulledWine(FieldReader r)
        {
            health = r.Float("health", 0f, 200f, "Lebenspunkte");
            seconds = r.Float("seconds", 1f, 120f, "Dauer der Wirkung");
            minGainSeconds = r.Float("minGainSeconds", 0f, 30f, "so viel muss ein zweiter Einsatz die Wirkung wenigstens verlängern");
            damageFactor = r.Float("damageFactor", 1f, 3f, "Schadensfaktor");
            aimSwayRadians = r.Float("aimSwayDegrees", 0f, 15f, "Schwanken beim Zielen nach jeder Seite") * Math.MathUtil.DegreesToRadians;
        }

        public override string Refusal(FloorState floor, Player player)
        {
            bool helps = health > 0f && player.Health < player.MaxHealth || player.Status.Has(StatusKind.Chilled)
                || seconds - player.Inventory.WineLeft >= minGainSeconds;
            return helps ? null : RefusalKeys.AlreadyActive;
        }

        public override void Execute(FloorContext c, Player player)
        {
            HealService.Heal(c, player, health, player.Id);
            StatusService.End(c, player, StatusKind.Chilled);
            InventoryState inventory = player.Inventory;
            inventory.WineLeft = MathF.Max(inventory.WineLeft, seconds);
            inventory.WineDamageFactor = damageFactor;
            inventory.WineSwayRadians = aimSwayRadians;
        }
    }
}
