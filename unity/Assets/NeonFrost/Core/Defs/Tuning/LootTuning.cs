using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Beute, Funde und Belohnungen. Datei: tuning/loot.json.</summary>
    public sealed class LootTuning
    {
        internal LootTuning(FieldReader r)
        {
            CreditsFactor = r.Float("creditsFactor", 0f, 10f, "Faktor auf die Credits besiegter Gegner");
            PsychoCredits = r.Int("psychoCredits", 0, 5000, "Credits eines Cyberpsychos");
            PsychoModChance = r.Float("psychoModChance", 0f, 1f, "Anteil der Cyberpsychos, die ein Implantat fallen lassen");
            BossCredits = r.Int("bossCredits", 0, 5000, "zusätzliche Credits eines Bosses");
            AmmoChance = r.Float("ammoChance", 0f, 1f, "Anteil der Gegner mit Munition");
            ItemChance = r.Float("itemChance", 0f, 1f, "Anteil der Gegner mit einem Item");
            WeaponChanceEarly = r.Float("weaponChanceEarly", 0f, 1f, "Anteil der Gegner mit einer Waffe auf den ersten Ebenen");
            WeaponChance = r.Float("weaponChance", 0f, 1f, "Anteil der Gegner mit einer Waffe danach");
            EarlyFloors = r.Int("earlyFloors", 0, 20, "so viele Ebenen gelten als erste Ebenen");
            HealingKeepChance = r.Float("healingKeepChance", 0f, 1f, "Anteil ausgewürfelter Heilung, der wirklich fällt");
            TierRollPerFloor = r.Float("tierRollPerFloor", 0f, 1f, "Zuschlag auf den Stufenwurf einer Waffe je Ebene");
            TierRollElite = r.Float("tierRollElite", 0f, 1f, "Zuschlag auf den Stufenwurf bei Elite-Gegnern");
            TierTwoRoll = r.Float("tierTwoRoll", 0f, 5f, "ab diesem Wurf ist die Waffe Stufe 2");
            TierThreeRoll = r.Float("tierThreeRoll", 0f, 5f, "ab diesem Wurf ist die Waffe Stufe 3");
            ModFallbackCredits = r.Int("modFallbackCredits", 0, 5000, "Credits statt eines Implantats, fester Teil");
            ModFallbackCreditsPerFloor = r.Int("modFallbackCreditsPerFloor", 0, 1000, "Credits statt eines Implantats, je Ebene");
            SilentBonusCredits = r.Int("silentBonusCredits", 0, 1000, "Bonus für einen Auftrag ohne Alarm, fester Teil");
            SilentBonusCreditsPerFloor = r.Int("silentBonusCreditsPerFloor", 0, 1000, "Bonus für einen Auftrag ohne Alarm, je Ebene");
            FloorCredits = r.Int("floorCredits", 0, 1000, "Credits eines Funds auf der Ebene, fester Teil");
            FloorCreditsPerFloor = r.Int("floorCreditsPerFloor", 0, 1000, "Credits eines Funds auf der Ebene, je Ebene");
            PickupRangePx = r.Float("pickupRangePx", 5f, 200f, "so nah wird ein Fund aufgehoben");
            CreditMagnetRangePx = r.Float("creditMagnetRangePx", 0f, 1000f, "so weit fliegen Credits heran");
            MagnetDelaySeconds = r.Float("magnetDelaySeconds", 0f, 5f, "Zeit nach dem Fallen, bevor etwas heranfliegt");
            MagnetSpeedPxPerSecond = r.Float("magnetSpeedPxPerSecond", 20f, 2000f, "Tempo heranfliegender Funde");
            TreeHealth = r.Float("treeHealth", 0f, 200f, "Leben je Bruder am Weihnachtsbaum, einmal je Ebene");
            TreeItem = r.Key("treeItem", ContentKinds.Items, "liegt immer unter dem Weihnachtsbaum");
            TreeSecondItems = r.KeyList("treeSecondItems", ContentKinds.Items, 1, 20,
                "Auswahl für das Geschenk des zweiten Bruders unter dem Weihnachtsbaum");
            EliteWeaponRoll = r.Float("eliteWeaponRoll", 0f, 1f,
                "Elite-Gegner: Wurf bis zu dieser Grenze bringt eine Waffe, wenn sonst nichts fiel");
            EliteModRoll = r.Float("eliteModRoll", 0f, 1f, "Elite-Gegner: Wurf ab dieser Grenze bringt ein Implantat");
            PsychoCreditsPerFloor = r.Int("psychoCreditsPerFloor", 0, 1000,
                "zusätzliche Credits eines Cyberpsychos ohne Implantat, je Ebene");
            PsychoWeaponBonus = r.Int("psychoWeaponBonus", 0, 20, "Waffe eines Cyberpsychos: so oft zählt tierRollElite");
            BossWeaponBonus = r.Int("bossWeaponBonus", 0, 20,
                "Waffe eines Bosses: so oft zählt tierRollElite");
            NoHealingCredits = r.Int("noHealingCredits", 0, 1000, "Credits statt nicht behaltener Heilung, fester Teil");
            NoHealingCreditsPerFloor = r.Int("noHealingCreditsPerFloor", 0, 1000,
                "Credits statt nicht behaltener Heilung, je Ebene");
            AmmoChanceEarly = r.Float("ammoChanceEarly", 0f, 1f, "Anteil der Gegner mit Munition auf den ersten Ebenen");
            EarlyGunsFirstFloor = r.KeyList("earlyGunsFirstFloor", ContentKinds.Weapons, 1, 20,
                "Auswahl für die Waffe nahe dem Start auf Ebene 1");
            EarlyGuns = r.KeyList("earlyGuns", ContentKinds.Weapons, 1, 20, "Auswahl für die Waffe nahe dem Start danach");
        }

        public float CreditsFactor { get; }
        public int PsychoCredits { get; }
        public float PsychoModChance { get; }
        public int BossCredits { get; }
        public float AmmoChance { get; }
        public float ItemChance { get; }
        public float WeaponChanceEarly { get; }
        public float WeaponChance { get; }
        public int EarlyFloors { get; }
        public float HealingKeepChance { get; }
        public float TierRollPerFloor { get; }
        public float TierRollElite { get; }
        public float TierTwoRoll { get; }
        public float TierThreeRoll { get; }
        public int ModFallbackCredits { get; }
        public int ModFallbackCreditsPerFloor { get; }
        public int SilentBonusCredits { get; }
        public int SilentBonusCreditsPerFloor { get; }
        public int FloorCredits { get; }
        public int FloorCreditsPerFloor { get; }
        public float PickupRangePx { get; }
        public float CreditMagnetRangePx { get; }
        public float MagnetDelaySeconds { get; }
        public float MagnetSpeedPxPerSecond { get; }
        public float TreeHealth { get; }
        public string TreeItem { get; }
        public IReadOnlyList<string> TreeSecondItems { get; }
        public float EliteWeaponRoll { get; }
        public float EliteModRoll { get; }
        public int PsychoCreditsPerFloor { get; }
        public int PsychoWeaponBonus { get; }
        public int BossWeaponBonus { get; }
        public int NoHealingCredits { get; }
        public int NoHealingCreditsPerFloor { get; }
        public float AmmoChanceEarly { get; }
        public IReadOnlyList<string> EarlyGunsFirstFloor { get; }
        public IReadOnlyList<string> EarlyGuns { get; }
    }
}
