using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Entscheidet, was es kostet, wenn alle Brüder am Boden liegen: Klon-Chip, Rückfall oder Ende. Das Spiel (ReviveSystem)
    /// und der Spielstand beim Verlassen (Checkpoint) fragen dieselben Funktionen, darum gibt es keinen freien Ausweg.
    /// </summary>
    internal static class Setback
    {
        /// <summary>Kommt ein Rückfall noch in Frage? Nie auf der ersten Ebene und nur begrenzt oft je Lauf.</summary>
        public static bool IsAllowed(TuningSet tuning, RunState run)
        {
            return run.Floor > 1 && run.Setbacks < tuning.Run.MaxSetbacks;
        }

        /// <summary>Ebene, auf der es nach einem Rückfall weitergeht.</summary>
        public static int FloorAfter(RunState run)
        {
            return System.Math.Max(1, run.Floor - 1);
        }

        /// <summary>Was die Brüder nach einem Rückfall noch an Credits haben, abgerundet.</summary>
        public static int CreditsAfter(TuningSet tuning, int credits)
        {
            return (int)System.MathF.Floor(credits * tuning.Revive.SetbackCreditsFraction);
        }
    }
}
