using System;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Items
{
    /// <summary>Stim: macht schneller und lädt die Fähigkeit rascher.</summary>
    internal sealed class Stimulate : ItemUse
    {
        private readonly float seconds;
        private readonly float minGainSeconds;
        private readonly float speedFactor;
        private readonly float abilityRechargeFactor;

        public Stimulate(FieldReader r)
        {
            seconds = r.Float("seconds", 1f, 120f, "Dauer der Wirkung");
            minGainSeconds = r.Float("minGainSeconds", 0f, 30f, "so viel muss ein zweiter Einsatz die Wirkung wenigstens verlängern");
            speedFactor = r.Float("speedFactor", 1f, 2f, "Tempofaktor");
            abilityRechargeFactor = r.Float("abilityRechargeFactor", 1f, 5f, "Faktor auf das Laden der Fähigkeit");
        }

        public override string Refusal(FloorState floor, Player player)
        {
            return seconds - player.Inventory.StimLeft >= minGainSeconds ? null : RefusalKeys.AlreadyActive;
        }

        public override void Execute(FloorContext c, Player player)
        {
            InventoryState inventory = player.Inventory;
            inventory.StimLeft = MathF.Max(inventory.StimLeft, seconds);
            inventory.StimSpeedFactor = speedFactor;
            inventory.StimAbilityFactor = abilityRechargeFactor;
        }
    }
}
