using System.Collections.Generic;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Items;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Entscheidet für den Bot, welches Item und wann die Fähigkeit dran ist: heilen bei wenig Leben, Stärkung und Würfe in
    /// längeren Kämpfen. Er drückt nur, wenn das Spiel es annähme.
    /// </summary>
    internal static class BotPockets
    {
        private const float HealBelowFraction = 0.45f;
        private const float ThrowAfterSeconds = 2.5f;
        private const float MinThrowPx = 150f;

        /// <summary>Tasten für diesen Augenblick: weiterschalten, benutzen, Fähigkeit oder nichts.</summary>
        /// <param name="foe">Der Gegner in Sicht; null heißt: gerade kein Kampf.</param>
        public static Buttons Choose(FloorContext c, Player player, Npc foe, float foeDistancePx, float fightSeconds)
        {
            IReadOnlyList<ItemStack> items = player.Inventory.Items;
            for (int i = 0; i < items.Count; i++)
            {
                ItemUse use = c.Blocks.Item(items[i].Item);
                if (use != null && IsWanted(c, player, c.Content.Items[items[i].Item], foe, foeDistancePx, fightSeconds)
                    && use.Refusal(c.Floor, player) == null)
                {
                    return i == player.Inventory.Selected ? Buttons.UseItem : Buttons.NextItem;
                }
            }

            Ability ability = foe == null || player.Ability.CooldownLeft > 0f ? null : c.Blocks.Ability(player.Class.Id);
            if (ability != null && player.Ability.MemoryMax > 0f && player.Ability.HackProgram != WantedHack(player, foe))
            {
                return Buttons.NextHack;
            }

            return ability != null && ability.Refusal(c.Floor, player) == null ? Buttons.Ability : Buttons.None;
        }

        /// <summary>Technik übernehmen, Menschen und Bosse kurzschließen: beides hilft im Kampf sofort und macht keinen Alarm.</summary>
        private static HackProgram WantedHack(Player player, Npc foe)
        {
            HackTargetKind kind = player.Ability.HackKind == HackTargetKind.None ? HackKinds.Of(foe) : player.Ability.HackKind;
            return HackKinds.IsFigure(kind) && kind != HackTargetKind.Robot || kind == HackTargetKind.None
                ? HackProgram.Short : HackProgram.Takeover;
        }

        private static bool IsWanted(FloorContext c, Player player, ItemDef item, Npc foe, float distancePx, float fightSeconds)
        {
            if (item.Use.NumberOr("health", 0f) > 0f)
            {
                return player.HealthFraction < HealBelowFraction;
            }

            // Karten und Dietriche benutzt die Tür selbst.
            if (foe == null || item.Use.NumberOr("locks", 0f) > 0f)
            {
                return false;
            }

            bool isForRobots = item.Use.NumberOr("robotRadiusPx", 0f) > 0f;
            bool isThrown = isForRobots || item.Use.NumberOr("radiusPx", 0f) > 0f;
            return !isThrown || fightSeconds > ThrowAfterSeconds && distancePx > MinThrowPx
                && (!isForRobots || foe.Body == BodyKind.Robot);
        }
    }
}
