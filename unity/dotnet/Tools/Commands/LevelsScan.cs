using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.World;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Lädt die Inhalte und prüft jede Karte auf Spielbarkeit; gemeinsam für den Befehl "levels" und die Prüfstufe.</summary>
    internal sealed class LevelsScan
    {
        private readonly List<LevelProblem> found = new List<LevelProblem>();

        private LevelsScan()
        {
        }

        /// <summary>Warum gar nicht geprüft wurde; leer, wenn geprüft wurde.</summary>
        public string Hindrance { get; private set; } = "";

        public int LevelCount { get; private set; }
        public IReadOnlyList<LevelProblem> Found => found;

        /// <summary>Mängel ohne die bloßen Warnungen.</summary>
        public int ErrorCount => found.Count(problem => !problem.IsWarning);

        /// <summary>Was auf den Karten gezählt und gemessen wurde.</summary>
        public IReadOnlyList<LevelMeasure> Measures { get; private set; } = System.Array.Empty<LevelMeasure>();

        /// <summary>Prüft alle Karten oder nur die eine mit dieser Kennung; leer heißt alle.</summary>
        public static LevelsScan Run(string contentFolder, string only)
        {
            var scan = new LevelsScan();
            ContentLoadResult content = ContentLoader.Load(new DirectoryContentSource(contentFolder));
            if (content.Problems.Count > 0)
            {
                scan.Hindrance = "Die Inhalte laden nicht fehlerfrei; Einzelheiten nennt \"check\".";
                return scan;
            }

            LevelDef[] levels = content.Db.Levels.All.Where(level => only.Length == 0 || level.Id == only).ToArray();
            scan.LevelCount = levels.Length;

            // Jede Prüfung baut sich ihre eigene Ebene und liest die Inhalte nur; darum dürfen alle zugleich laufen.
            scan.found.AddRange(levels.AsParallel().AsOrdered().SelectMany(level => LevelChecker.Check(content.Db, level)));
            scan.Measures = levels.Select(level => LevelChecker.Measure(content.Db, level)).ToArray();
            if (scan.LevelCount == 0)
            {
                scan.Hindrance = "Keine Karte mit der Kennung \"" + only + "\" in Content/levels.";
            }

            return scan;
        }
    }
}
