using NeonFrost.Tools.Measure;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Misst die Rechenzeit des Kerns je Schritt, während der Bot spielt, und vergleicht sie mit dem Budget der Ebene.</summary>
    internal sealed class SpeedCommand : ICommand
    {
        private const string Usage = "Aufruf: speed [--ebene n] [--etage n] "
            + "[--seed s1,s2] [--schritte k] [--klassen big,small] [--build a|b|c]";
        private const float KiloByte = 1024f;

        public string Name => "speed";
        public string Summary => "misst die Rechenzeit des Kerns je Schritt (Zusatz: --ebene n --seed 1,2 --build a|b|c)";

        public int Run(string[] args, ToolContext context)
        {
            if (!MeasureSetup.TryRead(args, context, Usage, out MeasureSetup setup))
            {
                return setup.ExitCode;
            }

            context.Out.WriteLine("Millisekunden je Schritt (60 je Sekunde), ohne Bild und ohne Bot. Mittel und Spitzen leiden, wenn der");
            context.Out.WriteLine(
                "Rechner ausgelastet ist; darum zählt für das Budget der übliche Wert (die Hälfte der Schritte ist schneller).");
            foreach (MeasuredFloor<SpeedMeter> floor in MeasuredFloor<SpeedMeter>.Play(setup.Content, setup.Options, setup.Build,
                () => new SpeedMeter(), isParallel: false))
            {
                Series time = floor.Meter.Milliseconds;
                float typical = time.At(0.5f);
                float budget = setup.Budgets.MillisecondsOn(floor.Result.Floor);
                context.Out.WriteLine("Ebene " + floor.Result.Floor + " (" + floor.Result.Level + "): üblich " + Series.Number(typical)
                    + "   Mittel " + Series.Number(time.Mean)
                    + "   99 % unter " + Series.Number(time.At(0.99f)) + "   höchstens " + Series.Number(time.Max)
                    + "   Speichermüll " + Series.Number(floor.Meter.BytesPerStep / KiloByte) + " KB je Schritt   "
                    + (budget <= 0f ? "kein Budget" : typical <= budget ? "im Budget von " + Series.Number(budget)
                        : "WARNUNG über dem Budget von " + Series.Number(budget)));
            }

            return 0;
        }
    }
}
