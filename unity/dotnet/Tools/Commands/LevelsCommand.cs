using NeonFrost.Core.World;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Prüft Karten auf Spielbarkeit: Start, Aufzug, Auftragsziele und Stationen erreichbar, niemand steckt fest.</summary>
    internal sealed class LevelsCommand : ICommand
    {
        public string Name => "levels";
        public string Summary => "misst und prüft alle Karten: Erreichbarkeit, Pflichtinhalte, Maße (Zusatz: Kennung einer Karte)";

        public int Run(string[] args, ToolContext context)
        {
            if (args.Length > 1)
            {
                context.Out.WriteLine("Erlaubt ist höchstens die Kennung einer Karte, zum Beispiel: levels e01_v01");
                return 2;
            }

            LevelsScan scan = LevelsScan.Run(context.ContentFolder, args.Length == 0 ? "" : args[0]);
            if (scan.Hindrance.Length > 0)
            {
                context.Out.WriteLine(scan.Hindrance);
                return 1;
            }

            foreach (LevelMeasure measure in scan.Measures)
            {
                context.Out.WriteLine(Describe(measure));
            }

            foreach (LevelProblem problem in scan.Found)
            {
                context.Out.WriteLine(LevelsStage.ToFinding(problem).Format());
            }

            context.Out.WriteLine("KARTEN: " + scan.LevelCount + " geprüft, " + scan.ErrorCount + " Fehler, "
                + (scan.Found.Count - scan.ErrorCount) + " Warnungen.");
            return scan.ErrorCount == 0 ? 0 : 1;
        }

        private static string Describe(LevelMeasure level)
        {
            return level.Level + ": " + level.WalkableTiles + " begehbare Kacheln, Aufzug " + (int)level.ElevatorDistanceTiles
                + " Kacheln entfernt" + (level.ArenaWidthTiles > 0f
                    ? ", Arena " + (int)level.ArenaWidthTiles + " x " + (int)level.ArenaHeightTiles : "")
                + "; Räume " + level.Rooms + " (Läden " + level.Shops + ", Wohnungen " + level.Homes + ", Bars " + level.Bars
                + ", geheim " + level.SecretRooms + "); Stationen " + level.Stations + ", Figuren " + level.Spawns + ", Fundstücke "
                + level.Pickups + " (Waren " + level.Wares + "), Lichter " + level.Lights
                + "; Bäume " + level.Trees + ", Schneemänner " + level.Snowmen
                + ", Geschenke " + level.Presents;
        }
    }
}
