using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält Preise, Dienste und Vorfälle. Ware im Laden: Grundpreis × Viertel × höchstens zwei weitere Quellen (Ereignis,
    /// Sonne). Dienste: Grundpreis samt Zuschlag je Ebene × dieselben zwei Quellen. Gerechnet wird nur in Run/Prices.
    /// Datei: tuning/economy.json.
    /// </summary>
    public sealed class EconomyTuning
    {
        private const int DistrictCount = 5;

        internal EconomyTuning(FieldReader r)
        {
            StartCredits = r.Int("startCredits", 0, 5000, "Credits zu Beginn eines Laufs");
            PriceStepCredits = r.Int("priceStepCredits", 1, 100, "Preise sind Vielfache davon");
            ShopDistrictFactors = r.FloatList("shopDistrictFactors", 0.1f, 5f, DistrictCount, DistrictCount,
                "Ladenfaktor je Viertel, von der Unterstadt bis zum Nordturm");
            ShopPriceMin = r.Int("shopPriceMin", 0, 1000, "billigste Ware im Laden in Credits");
            ShopPriceMax = r.Int("shopPriceMax", 1, 5000, "teuerste Ware im Laden in Credits");
            ShopAmmoPrice = r.Int("shopAmmoPrice", 1, 1000, "Munition im Laden, Grundpreis in Credits");
            SellHoldSeconds = r.Float("sellHoldSeconds", 0f, 10f, "so lange muss Interagieren gehalten werden, um eine Waffe zu verkaufen");
            SellFraction = r.Float("sellFraction", 0f, 1f, "Anteil des Ladenpreises, den der Laden für eine Waffe zahlt");
            WinePrice = r.Int("winePrice", 0, 5000, "Glühwein an der Bar, Grundpreis in Credits");
            WinePricePerFloor = r.Int("winePricePerFloor", 0, 1000, "Glühwein an der Bar, je Ebene");
            HealPrice = r.Int("healPrice", 0, 5000, "Heilung beim Doc, Grundpreis in Credits");
            HealPricePerFloor = r.Int("healPricePerFloor", 0, 1000, "Heilung beim Doc, je Ebene");
            AmmoPrice = r.Int("ammoPrice", 0, 5000, "Munition, Grundpreis in Credits");
            AmmoPricePerFloor = r.Int("ammoPricePerFloor", 0, 1000, "Munition, je Ebene");
            PlatesPrice = r.Int("platesPrice", 0, 5000, "Panzerplatten, Grundpreis in Credits");
            PlatesPricePerFloor = r.Int("platesPricePerFloor", 0, 1000, "Panzerplatten, je Ebene");
            TierTwoGunPrice = r.Int("tierTwoGunPrice", 0, 5000, "Waffe der Stufe 2 beim Waffenhändler, Grundpreis in Credits");
            TierTwoGunPricePerFloor = r.Int("tierTwoGunPricePerFloor", 0, 1000, "Waffe der Stufe 2 beim Waffenhändler, je Ebene");
            TierThreeGunPrice = r.Int("tierThreeGunPrice", 0, 5000, "Waffe der Stufe 3 beim Waffenhändler, Grundpreis in Credits");
            TierThreeGunPricePerFloor = r.Int("tierThreeGunPricePerFloor", 0, 1000, "Waffe der Stufe 3 beim Waffenhändler, je Ebene");
            ModPrice = r.Int("modPrice", 0, 5000, "Implantat beim Doc, Grundpreis in Credits");
            ModPricePerFloor = r.Int("modPricePerFloor", 0, 1000, "Implantat beim Doc, je Ebene");
            MercenaryPrice = r.Int("mercenaryPrice", 0, 5000, "Söldnerin, Grundpreis in Credits");
            MercenaryPricePerFloor = r.Int("mercenaryPricePerFloor", 0, 1000, "Söldnerin, je Ebene");
            InfoPrice = r.Int("infoPrice", 0, 5000, "Auskunft, Grundpreis in Credits");
            InfoPricePerFloor = r.Int("infoPricePerFloor", 0, 1000, "Auskunft, je Ebene");
            KeycardPrice = r.Int("keycardPrice", 0, 5000, "Schlüsselkarte bei der Fixerin, Grundpreis in Credits");
            KeycardPricePerFloor = r.Int("keycardPricePerFloor", 0, 1000, "Schlüsselkarte bei der Fixerin, je Ebene");
            BribePrice = r.Int("bribePrice", 0, 5000, "Bestechung eines Polizisten, Grundpreis in Credits");
            BribePricePerFloor = r.Int("bribePricePerFloor", 0, 1000, "Bestechung eines Polizisten, je Ebene");
            BribeMaxStars = r.Int("bribeMaxStars", 1, 6, "bis zu so vielen Sternen nimmt ein Polizist Geld");
            GuardBribePrice = r.Int("guardBribePrice", 0, 5000, "Bestechung einer Wache, Grundpreis in Credits");
            GuardBribePricePerFloor = r.Int("guardBribePricePerFloor", 0, 1000, "Bestechung einer Wache, je Ebene");
            GuardBribeRadiusPx = r.Float("guardBribeRadiusPx", 0f, 2000f, "so weit schließt eine bestochene Wache Türen auf");
            ChipPrice = r.Int("chipPrice", 0, 5000, "Klon-Chip, Grundpreis in Credits");
            ChipPricePerFloor = r.Int("chipPricePerFloor", 0, 1000, "Klon-Chip, je Ebene");
            BarWineHealth = r.Float("barWineHealth", 0f, 200f, "Leben durch Glühwein an der Bar");
            BarWineSeconds = r.Float("barWineSeconds", 0f, 300f, "Dauer der Stärkung durch Glühwein an der Bar");
            BarWineDamageFactor = r.Float("barWineDamageFactor", 1f, 3f, "Schadensfaktor durch Glühwein an der Bar");
            AmmoMagazineFraction = r.Float("ammoMagazineFraction", 0f, 5f, "Munition je Kauf oder Fund als Anteil von maxAmmo der Waffe");
            PlatesShield = r.Float("platesShield", 0f, 500f, "Schild durch Panzerplatten");
            PlatesMaxShield = r.Float("platesMaxShield", 0f, 500f, "höchster Schild durch Panzerplatten");
            SavedShopFactor = r.Float("savedShopFactor", 0.1f, 2f, "Ladenfaktor, nachdem die Brüder den Händler gerettet haben");
            LostShopFactor = r.Float("lostShopFactor", 0.1f, 5f, "Ladenfaktor, nachdem Schutzgeld bezahlt wurde");
            DealerTierThreeFromFloor = r.Int("dealerTierThreeFromFloor", 1, 20, "ab dieser Ebene hat der Waffenhändler Stufe 3");
            TerminalRadiusPx = r.Float("terminalRadiusPx", 0f, 5000f, "so weit schaltet ein Terminal Kameras und Geschütze aus");
            TerminalOffSeconds = r.Float("terminalOffSeconds", 0f, 600f, "so lange bleiben sie aus");
            Incidents = new IncidentTuning(r.Object("incidents", "Vorfälle auf der Straße"));
        }

        public int StartCredits { get; }
        public int PriceStepCredits { get; }
        public IReadOnlyList<float> ShopDistrictFactors { get; }
        public int ShopPriceMin { get; }
        public int ShopPriceMax { get; }
        public int ShopAmmoPrice { get; }
        public float SellHoldSeconds { get; }
        public float SellFraction { get; }
        public int WinePrice { get; }
        public int WinePricePerFloor { get; }
        public int HealPrice { get; }
        public int HealPricePerFloor { get; }
        public int AmmoPrice { get; }
        public int AmmoPricePerFloor { get; }
        public int PlatesPrice { get; }
        public int PlatesPricePerFloor { get; }
        public int TierTwoGunPrice { get; }
        public int TierTwoGunPricePerFloor { get; }
        public int TierThreeGunPrice { get; }
        public int TierThreeGunPricePerFloor { get; }
        public int ModPrice { get; }
        public int ModPricePerFloor { get; }
        public int MercenaryPrice { get; }
        public int MercenaryPricePerFloor { get; }
        public int InfoPrice { get; }
        public int InfoPricePerFloor { get; }
        public int KeycardPrice { get; }
        public int KeycardPricePerFloor { get; }
        public int BribePrice { get; }
        public int BribePricePerFloor { get; }
        public int BribeMaxStars { get; }
        public int GuardBribePrice { get; }
        public int GuardBribePricePerFloor { get; }
        public float GuardBribeRadiusPx { get; }
        public int ChipPrice { get; }
        public int ChipPricePerFloor { get; }
        public float BarWineHealth { get; }
        public float BarWineSeconds { get; }
        public float BarWineDamageFactor { get; }
        public float AmmoMagazineFraction { get; }
        public float PlatesShield { get; }
        public float PlatesMaxShield { get; }
        public float SavedShopFactor { get; }
        public float LostShopFactor { get; }
        public int DealerTierThreeFromFloor { get; }
        public float TerminalRadiusPx { get; }
        public float TerminalOffSeconds { get; }
        public IncidentTuning Incidents { get; }
    }
}
