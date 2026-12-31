using System.Collections.Generic;
using System.Linq;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Measure;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Stufe nur für "voll": misst die Ruhe im Kampf auf den Ebenen mit Vergleichswert. Zu viel Betrieb ist eine Warnung, kein
    /// Fehler: Der Bot spielt anders als die Brüder, und eine Messung schwankt.
    /// </summary>
    internal sealed class CalmStage : IStage
    {
        private static readonly IReadOnlyList<ulong> Seeds = new[] { 1UL, 2UL, 3UL, 4UL };

        private readonly BuildStage buildStage;
        private readonly ContentStage contentStage;

        public CalmStage(BuildStage buildStage, ContentStage contentStage)
        {
            this.buildStage = buildStage;
            this.contentStage = contentStage;
        }

        public string Title => "Ruhe im Kampf";

        public void Run(ToolContext context, CheckReport report)
        {
            if (!buildStage.Succeeded || contentStage.Failed)
            {
                report.Skip("Gemessen wird erst, wenn Bau und Inhalte in Ordnung sind.");
                return;
            }

            if (!MeasureSetup.TryRead(System.Array.Empty<string>(), context, "", out MeasureSetup setup))
            {
                report.Skip("Inhalte oder Vergleichswerte ließen sich nicht laden; der Grund steht darüber.");
                return;
            }

            setup.Options.Seeds = Seeds;
            foreach (IGrouping<int, MeasuredFloor<CalmMeter>> floor in MeasuredFloor<CalmMeter>
                .Play(setup.Content, setup.Options, setup.Build, () => new CalmMeter(), isParallel: true)
                .GroupBy(measured => measured.Result.Floor))
            {
                AddFloor(setup.Budgets, floor.Key, floor.Select(measured => measured.Meter).ToArray(), report);
            }
        }

        // Alle Kampfsekunden aller Partien zusammen: So wiegt eine kurze Partie nicht so viel wie eine lange.
        internal static void AddFloor(Budgets budgets, int floor, CalmMeter[] meters, CheckReport report)
        {
            Series bullets = Series.Pool(meters.Select(meter => meter.Bullets));
            Series fighting = Series.Pool(meters.Select(meter => meter.Fighting));
            report.Note("Ebene " + floor + ": Gegnerkugeln " + bullets.Describe() + ", Gegner im Kampf " + fighting.Describe()
                + " (Mittel / 90 % / höchstens, " + bullets.Count + " Kampfsekunden)");
            string warning = CalmCommand.Warning(budgets, floor, bullets, fighting);
            if (warning.Length > 0)
            {
                report.Add(new Finding("RUHE", "Kämpfe sind hektischer als in der gespielten Fassung",
                    "dotnet/Tools/" + Budgets.FileName, 0,
                    "Ebene " + floor + ": " + warning, "Weniger Gegner zugleich oder längere Pausen (Content/tuning/calm.json, "
                        + "Content/floors). Einzelheiten: dotnet run --project dotnet/Tools -- calm --ebene " + floor, true));
            }
        }
    }
}
