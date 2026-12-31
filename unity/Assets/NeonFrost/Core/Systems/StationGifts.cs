using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Geschenke: Die auf der Karte gehen auf, sobald ein Bruder darüberläuft, ganz ohne Taste; die unter dem Weihnachtsbaum
    /// fallen, wenn ihn jemand benutzt. Chancen stehen am Ding gift, die Geschenke des Baums in tuning/loot.
    /// </summary>
    internal static class StationGifts
    {
        // Eine Waffe aus einem Geschenk zählt beim Stufenwurf wie die eines Elite-Gegners.
        private const int WeaponBonus = 1;

        // Plätze unter dem Baum, von seinem Mittelpunkt aus: links, rechts und davor, damit man jedes Geschenk einzeln sieht.
        private const float TreeSidePx = 40f;
        private const float TreeBelowPx = 50f;
        private const float TreeFrontPx = 70f;

        public static void Step(FloorContext c)
        {
            foreach (Prop prop in c.Floor.PropList)
            {
                PropInteractionDef def = prop.Def.Interaction;
                if (def == null || def.Kind != PropInteractionKind.Gift || prop.State.IsUsed)
                {
                    continue;
                }

                foreach (Player player in c.Floor.PlayerList)
                {
                    if (player.IsStanding && Vec2.Distance(player.Pos, prop.Pos) < def.RadiusPx)
                    {
                        Open(c, player, prop);
                        break;
                    }
                }
            }
        }

        /// <summary>Eine Waffe und eine feste Kleinigkeit; spielen beide, dazu etwas für den zweiten Bruder.</summary>
        public static void DropUnderTree(FloorContext c, Prop tree)
        {
            LootTuning loot = c.Tuning.Loot;
            LootRolls.DropWeapon(c, tree.Pos + new Vec2(-TreeSidePx, TreeBelowPx), WeaponBonus);
            if (c.Floor.PlayerList.Count > 1)
            {
                LootService.Drop(c, c.Loot.Pick(loot.TreeSecondItems), tree.Pos + new Vec2(TreeSidePx, TreeBelowPx));
            }

            LootService.Drop(c, loot.TreeItem, tree.Pos + new Vec2(0f, TreeFrontPx));
            c.Notice("notices.tree_gifts");
        }

        private static void Open(FloorContext c, Player player, Prop gift)
        {
            // Zerstört heißt hier: Bild, Licht und Schatten sind weg. Übrig bleibt nur der Inhalt.
            gift.State.IsUsed = true;
            gift.IsDestroyed = true;
            PropInteractionDef def = gift.Def.Interaction;
            c.Emit(new SimEvent(SimEventKind.PropUsed, player.Id, gift.Id, gift.Pos, key: gift.Def.Id));
            float roll = c.Loot.NextFloat();
            if (roll < def.CreditsChance)
            {
                LootService.Drop(c, PickupKeys.Credits, gift.Pos, c.Loot.RangeInt(def.CreditsMin, def.CreditsMax + 1));
            }
            else if (roll < def.CreditsChance + def.ItemChance)
            {
                LootRolls.DropItem(c, gift.Pos);
            }
            else if (roll < def.CreditsChance + def.ItemChance + def.WeaponChance)
            {
                LootRolls.DropWeapon(c, gift.Pos, WeaponBonus);
            }
            else
            {
                LootRolls.DropMod(c, gift.Pos);
            }
        }
    }
}
