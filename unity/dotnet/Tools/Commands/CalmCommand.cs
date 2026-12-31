using NeonFrost.Core.Content;
using NeonFrost.Core.Run;
using NeonFrost.Tools.Measure;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Misst, wie ruhig die Kämpfe sind, während der Bot spielt (W-10), und vergleicht mit den Werten der gespielten Fassung.
    /// </summary>
    internal sealed class CalmCommand : ICommand
    {
        private const string Usage = "Aufruf: calm [--ebene n] [--etage n] "
            + "[--seed s1,s2] [--schritte k] [--klassen big,small] [--build a|b|c]";
        private const float PeakShare = 0.9f;

        public string Name => "calm";
        public string Summary => "misst, wie viel im Kampf zugleich geschieht (Zusatz: --ebene n --seed 1,2 --build a|b|c)";

        public int Run(string[] args, ToolContext context)
        {
            if (!MeasureSetup.TryRead(args, context, Usage, out MeasureSetup setup))
            {
                return setup.ExitCode;
            }

            context.Out.WriteLine("Je Kampfsekunde: Mittel / 90 % / höchstens. Der Bot spielt nicht wie ein Mensch (W-20).");
            foreach (MeasuredFloor<CalmMeter> floor in MeasuredFloor<CalmMeter>.Play(setup.Content, setup.Options, setup.Build,
                () => new CalmMeter(), isParallel: true))
            {
                CalmMeter meter = floor.Meter;
                context.Out.WriteLine(BotPlay.Describe(floor.Result));
                context.Out.WriteLine("   Kampfsekunden " + meter.Bullets.Count + "   Gegnerkugeln " + meter.Bullets.Describe()
                    + "   Gegner im Kampf " + meter.Fighting.Describe());
                context.Out.WriteLine("   Angreifer " + meter.Attackers.Describe() + "   Treffer an den Brüdern " + meter.Hurts.Describe()
                    + "   wartend " + meter.Waiting.Describe());
                string warning = Warning(setup.Budgets, floor.Result.Floor, meter.Bullets, meter.Fighting);
                if (warning.Length > 0)
                {
                    context.Out.WriteLine("   WARNUNG " + warning);
                }
            }

            return 0;
        }

        /// <summary>Nennt, was deutlich über der gespielten Fassung liegt: im Mittel oder in jeder zehnten Sekunde; sonst leer.</summary>
        public static string Warning(Budgets budgets, int floor, Series bullets, Series fighting)
        {
            string first = Warning(budgets, "Gegnerkugeln", bullets, budgets.BulletsOn(floor));
            string second = Warning(budgets, "Gegner im Kampf", fighting, budgets.FightingOn(floor));
            return first + (first.Length > 0 && second.Length > 0 ? ", " : "") + second;
        }

        private static string Warning(Budgets budgets, string what, Series measured, float reference)
        {
            if (budgets.IsTooHigh(measured.Mean, reference))
            {
                return what + " im Mittel " + Series.Number(measured.Mean) + " statt " + Series.Number(reference);
            }

            return budgets.IsPeakTooHigh(measured.At(PeakShare), reference)
                ? what + " in jeder zehnten Sekunde " + Series.Number(measured.At(PeakShare)) + " oder mehr, im Mittel üblich "
                    + Series.Number(reference)
                : "";
        }
    }
}
