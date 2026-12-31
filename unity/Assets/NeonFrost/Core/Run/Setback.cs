using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Entscheidet, was es kostet, wenn alle Brüder am Boden liegen: Klon-Chip, Rückfall oder Ende. Das Spiel (ReviveSystem)
    /// und der Spielstand beim Verlassen (Checkpoint) fragen dieselben Funktionen, darum gibt es keinen freien Ausweg.
    /// </summary>
    internal static class Setback
    {
        /// <summary>Kommt ein Rückfall noch in Frage? Nie ganz unten und nur begrenzt oft je Lauf.</summary>
        public static bool IsAllowed(TuningSet tuning, RunState run)
        {
            return (run.Floor > 1 || run.Stage > 1) && run.Setbacks < tuning.Run.MaxSetbacks;
        }

        /// <summary>Ebene, auf der es nach einem Rückfall weitergeht.</summary>
        public static int FloorAfter(RunState run)
        {
            return run.Stage > 1 ? run.Floor : System.Math.Max(1, run.Floor - 1);
        }

        /// <summary>
        /// Führt den Lauf eine Etage tiefer, von der untersten eine Ebene, und lost dort die Karte aus. Was es kostet, verrechnet
        /// der Aufrufer.
        /// </summary>
        public static void FallBack(ContentDb content, RunState run)
        {
            run.Setbacks++;
            int floor = FloorAfter(run);
            run.Stage = floor == run.Floor ? System.Math.Max(1, run.Stage - 1) : FloorBuilder.FloorOf(content, floor).LastStage;
            run.Floor = floor;
            run.Level = FloorBuilder.PickLevel(content, run);
        }

        /// <summary>Was die Brüder nach einem Rückfall noch an Credits haben, abgerundet.</summary>
        public static int CreditsAfter(TuningSet tuning, int credits)
        {
            return (int)System.MathF.Floor(credits * tuning.Revive.SetbackCreditsFraction);
        }
    }
}
