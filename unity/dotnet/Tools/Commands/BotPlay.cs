using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Run;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Lässt den Bot Ebenen einzeln oder einen Lauf am Stück spielen und beschreibt das Ergebnis auf Deutsch.</summary>
    internal static class BotPlay
    {
        // Rückfälle verlängern einen Lauf; so viele Ebenen und Etagen spielt er höchstens, damit das Werkzeug immer endet.
        private const int MaxFloorsPerCampaign = 36;

        private const string StuckText = "festgesteckt";
        private const string OutOfStepsText = "Schritte aufgebraucht";

        /// <summary>
        /// Spielt jede Ebene als eigenen Lauf: So verdeckt eine Sackgasse unten keine weiter oben. Die Läufe teilen nur die
        /// Inhalte und lesen sie bloß; darum dürfen sie nebeneinander laufen.
        /// </summary>
        public static IEnumerable<BotFloorResult> Floors(ContentDb content, BotOptions options)
        {
            return Setups(content, options).AsParallel().AsOrdered().WithMergeOptions(ParallelMergeOptions.NotBuffered)
                .Select(setup => new BotRun(content, setup).PlayFloor(options.Steps));
        }

        /// <summary>
        /// Die einzelnen Ebenen, die gespielt werden sollen: je Startzahl alle oder die gewählte, im Turm jede Etage für sich.
        /// </summary>
        public static IEnumerable<RunSetup> Setups(ContentDb content, BotOptions options)
        {
            int chosen = options.Level.Length > 0 ? content.Levels[options.Level].Floor : options.Floor;
            int first = chosen > 0 ? chosen : 1;
            int last = chosen > 0 ? chosen : content.Tuning.Run.FloorCount;
            return options.Seeds.SelectMany(seed => Enumerable.Range(first, last - first + 1)
                .SelectMany(floor => StagesOf(content, options, floor), (floor, stage) => new RunSetup(
                    seed, options.BigClass, options.SmallClass, startFloor: floor, level: options.Level, startStage: stage)));
        }

        // Eine feste Karte legt ihre Etage selbst fest; dafür steht die 0.
        private static IEnumerable<int> StagesOf(ContentDb content, BotOptions options, int floor)
        {
            return options.Level.Length > 0 ? new[] { 0 }
                : options.Stage > 0 ? new[] { options.Stage }
                : Enumerable.Range(1, content.Floors.All[floor - 1].LastStage);
        }

        /// <summary>Gibt es Ebene, Karte und Klassen? Sonst druckt es den Grund.</summary>
        public static bool Accepts(ContentDb content, BotOptions options, ToolContext context)
        {
            if (options.Level.Length > 0 && !content.Levels.Contains(options.Level))
            {
                context.Out.WriteLine("Die Karte \"" + options.Level + "\" gibt es nicht. Kennungen sind die Dateinamen in Content/levels, "
                    + "zum Beispiel e07_v02.");
                return false;
            }

            if (options.Level.Length > 0 && options.Floor > 0 && content.Levels[options.Level].Floor != options.Floor)
            {
                context.Out.WriteLine("Die Karte \"" + options.Level + "\" gehört zu Ebene " + content.Levels[options.Level].Floor
                    + ". Lass --ebene weg.");
                return false;
            }

            if (options.Stage > 0 && (options.Level.Length > 0 || options.Floor < 1 || options.Floor > content.Tuning.Run.FloorCount
                || options.Stage > content.Floors.All[options.Floor - 1].LastStage))
            {
                context.Out.WriteLine("--etage braucht --ebene mit einer Ebene, die so viele Etagen hat, "
                    + "zum Beispiel --ebene 10 --etage 2, "
                    + "und geht nicht zusammen mit --karte.");
                return false;
            }

            if (options.Floor <= content.Tuning.Run.FloorCount && content.Classes.Contains(options.BigClass)
                && content.Classes.Contains(options.SmallClass))
            {
                return true;
            }

            context.Out.WriteLine("Diese Ebene oder Klasse gibt es nicht. Klassen: " + string.Join(", ", content.Classes.Ids));
            return false;
        }

        /// <summary>Spielt einen Lauf von Ebene 1 an, mit Ausrüstung, Rast und Rückfällen, bis er endet oder festhängt.</summary>
        public static IReadOnlyList<BotFloorResult> Campaign(ContentDb content, BotOptions options, ulong seed)
        {
            var results = new List<BotFloorResult>();
            var run = new BotRun(content, new RunSetup(seed, options.BigClass, options.SmallClass));
            while (results.Count < MaxFloorsPerCampaign)
            {
                BotFloorResult result = run.PlayFloor(options.Steps);
                results.Add(result);
                bool isOver = run.Session.Phase == SessionPhase.Victory || run.Session.Phase == SessionPhase.GameOver;
                if (isOver || IsStuck(result))
                {
                    break;
                }
            }

            return results;
        }

        /// <summary>Kam nicht weiter: ein Mangel der Karte oder der Regeln. Tot sein ist keiner.</summary>
        public static bool IsStuck(BotFloorResult result)
        {
            return result.Outcome == BotOutcome.Stuck || result.Outcome == BotOutcome.OutOfSteps;
        }

        /// <summary>Meldet eine Zeile von Describe ein Festhängen? Die Prüfung liest den Bot nur über seine Ausgabe.</summary>
        public static bool SaysStuck(string line)
        {
            return line.Contains(": " + StuckText + " ") || line.Contains(": " + OutOfStepsText + " ");
        }

        public static string Describe(BotFloorResult result)
        {
            string text = "Ebene " + result.Floor + (result.Stage > 0 ? ", Etage " + result.Stage : "") + " (" + result.Level + "): "
                + NameOf(result.Outcome) + " nach Schritt " + result.Steps
                + " (" + (result.Steps / Sim.TickRate) + " s), besiegt " + result.Kills + ", am Boden " + result.Downs;
            return result.Outcome == BotOutcome.Done
                ? text
                : text + ", bei x " + (int)result.Place.X + " y " + (int)result.Place.Y + ", " + result.Reason;
        }

        private static string NameOf(BotOutcome outcome)
        {
            switch (outcome)
            {
                case BotOutcome.Done:
                    return "geschafft";
                case BotOutcome.Setback:
                    return "Rückfall";
                case BotOutcome.Dead:
                    return "tot";
                case BotOutcome.Stuck:
                    return StuckText;
                default:
                    return OutOfStepsText;
            }
        }
    }
}
