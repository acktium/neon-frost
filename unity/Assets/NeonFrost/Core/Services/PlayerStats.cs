using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Berechnet jeden veränderlichen Wert eines Bruders: Grundwert, Dauerwirkungen, Mittel und Haltung, Umgebung.
    /// Regeln, Preview und Anzeige fragen alle hier; eine zweite Rechnung gibt es nicht.
    /// </summary>
    internal static class PlayerStats
    {
        private const string SneakName = "Schleichen";
        private const string WeaponName = "Waffe";
        private const string ChillName = "Kälte";
        private const string SlowName = "Verlangsamt";
        private const string SnowstormName = "Schneesturm";
        private const string WineName = "Glühwein";
        private const string StimName = "Stim";

        /// <summary>Wert zu einem Grundwert; während eines Schritts der übliche Weg.</summary>
        public static float Of(FloorContext c, Player player, Stat stat, float baseValue)
        {
            return Fill(c.Sheet.Start(stat, baseValue), c.Floor, c.Tuning, player).Value;
        }

        /// <summary>Lauftempo in Pixel je Sekunde mit allem, was gerade gilt.</summary>
        public static float SpeedOf(FloorContext c, Player player)
        {
            return Of(c, player, Stat.MoveSpeed, player.Class.SpeedPxPerSecond);
        }

        /// <summary>Trägt alle Quellen in ein Blatt ein; sheet.Explain erklärt danach den Rechenweg.</summary>
        public static StatSheet Fill(StatSheet sheet, FloorState floor, TuningSet tuning, Player player)
        {
            PassiveService.Contribute(sheet, floor, player);
            switch (sheet.Stat)
            {
                case Stat.MoveSpeed:
                    AddSpeedSources(sheet, floor, tuning, player);
                    break;
                case Stat.Damage when player.Inventory.WineLeft > 0f:
                    sheet.Multiply(StatSourceKind.Temporary, WineName, player.Inventory.WineDamageFactor);
                    break;
                case Stat.AbilityRecharge when player.Inventory.StimLeft > 0f:
                    sheet.Multiply(StatSourceKind.Temporary, StimName, player.Inventory.StimAbilityFactor);
                    break;
            }

            return sheet;
        }

        private static void AddSpeedSources(StatSheet sheet, FloorState floor, TuningSet tuning, Player player)
        {
            if (player.Motion.IsSneaking)
            {
                sheet.Multiply(StatSourceKind.Temporary, SneakName, tuning.Player.SneakSpeedFactor);
            }

            if (player.Inventory.StimLeft > 0f)
            {
                sheet.Multiply(StatSourceKind.Temporary, StimName, player.Inventory.StimSpeedFactor);
            }

            if (player.Status.Has(StatusKind.Chilled))
            {
                sheet.Multiply(StatSourceKind.Temporary, ChillName, tuning.Combat.ChillSpeedFactor);
            }

            if (player.Status.Has(StatusKind.Slowed))
            {
                sheet.Multiply(StatSourceKind.Temporary, SlowName, player.Status.SlowFactor);
            }

            sheet.Multiply(StatSourceKind.Surroundings, SnowstormName, WeatherSystem.SpeedFactor(tuning.Weather, floor, player.Pos));
            sheet.Multiply(StatSourceKind.Surroundings, WeaponName, player.Motion.WeaponSpeedFactor);
        }
    }
}
