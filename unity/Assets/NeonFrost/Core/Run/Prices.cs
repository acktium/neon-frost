using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Rechnet jeden Preis des Spiels. Ware: Grundpreis × Viertel × Ereignis × Wetter; Dienst: Grundpreis der Ebene × Ereignis ×
    /// Wetter. Als Ereignis zählt auch das Stadtgedächtnis.
    /// Mehr Quellen gibt es nicht, und jede steht mit Namen im Rechenweg (StatSheet.Explain).
    /// </summary>
    internal static class Prices
    {
        // Ab dieser Stärke gilt die Sonne als durchgebrochen; darunter blendet das Wetter noch über.
        private const float SunnyFrom = 0.5f;

        /// <summary>Rechenweg einer Ware im Laden, vor dem Runden.</summary>
        public static StatSheet Ware(StatSheet sheet, FloorContext c, int basePrice)
        {
            FloorDef floor = c.Floor.Def;
            sheet.Start(Stat.Price, basePrice);
            sheet.Multiply(StatSourceKind.Permanent, floor.DistrictName, c.Tuning.Economy.ShopDistrictFactors[(int)floor.District]);
            return WithEvents(sheet, c);
        }

        /// <summary>Rechenweg eines Dienstes, vor dem Runden.</summary>
        public static StatSheet Service(StatSheet sheet, FloorContext c, int basePrice, int perFloor)
        {
            return WithEvents(sheet.Start(Stat.Price, basePrice + perFloor * c.Floor.Number), c);
        }

        /// <summary>Preis eines Dienstes in Credits.</summary>
        public static int OfService(FloorContext c, int basePrice, int perFloor)
        {
            return RoundDown(c.Tuning.Economy, Service(c.Sheet, c, basePrice, perFloor).Value);
        }

        /// <summary>Preis einer Ware in Credits, auf Stufen gerundet und zwischen billigster und teuerster Ware.</summary>
        public static int OfWare(FloorContext c, int basePrice)
        {
            EconomyTuning economy = c.Tuning.Economy;
            float steps = MathF.Round(Ware(c.Sheet, c, basePrice).Value / economy.PriceStepCredits);
            return Math.MathUtil.Clamp((int)steps * economy.PriceStepCredits, economy.ShopPriceMin, economy.ShopPriceMax);
        }

        /// <summary>Klon-Chip am Lagerfeuer: Dort gibt es weder Wetter noch Ereignis.</summary>
        public static int OfChipAtRest(EconomyTuning economy, RunState run)
        {
            return RoundDown(economy, economy.ChipPrice + economy.ChipPricePerFloor * run.Floor);
        }

        /// <summary>Gemeinsamer Faktor aus Ereignis und Wetter; ändert er sich, werden die Preisschilder neu geschrieben.</summary>
        public static float EventFactor(FloorContext c)
        {
            return c.Floor.Stations.PriceFactor * SunFactor(c) * CampfireService.PriceFactor(c);
        }

        private static StatSheet WithEvents(StatSheet sheet, FloorContext c)
        {
            float rescued = c.Floor.Stations.PriceFactor;
            sheet.Multiply(StatSourceKind.Temporary, rescued < 1f ? "Händler gerettet" : "Schutzgeld", rescued);
            sheet.Multiply(StatSourceKind.Temporary, "Stadtgedächtnis", CampfireService.PriceFactor(c));
            sheet.Multiply(StatSourceKind.Surroundings, "Sonne", SunFactor(c));
            return sheet;
        }

        private static float SunFactor(FloorContext c)
        {
            return c.Floor.Weather.Sun >= SunnyFrom ? c.Tuning.Weather.SunShopFactor : 1f;
        }

        private static int RoundDown(EconomyTuning economy, float value)
        {
            return (int)MathF.Floor(value / economy.PriceStepCredits) * economy.PriceStepCredits;
        }
    }
}
