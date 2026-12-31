using System;
using System.Collections.Generic;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A6: hält Uhr, fremden Zufall, Dateien, Threads, Konsole und catch aus dem Kern heraus.</summary>
    internal sealed class CorePurityRule : IRule
    {
        private const string ContentFolder = "Assets/NeonFrost/Core/Content/";
        private const string TimeRemedy = "Zeit ist im Kern Sim.Dt je Schritt, nie die Uhr.";
        private const string FileRemedy = "Dateien liest nur Core/Content über IContentSource; gespeichert wird im Host.";

        private static readonly ForbiddenPattern[] Everywhere =
        {
            new ForbiddenPattern("DateTime", @"\bDateTime(?:Offset)?\b", TimeRemedy),
            new ForbiddenPattern("Stopwatch", @"\bStopwatch\b", TimeRemedy),
            new ForbiddenPattern("Environment", @"\bEnvironment\s*\.", TimeRemedy),
            new ForbiddenPattern("System.Random", @"\bSystem\s*\.\s*Random\b|\bnew\s+Random\s*\(", "Nimm den passenden Strom von Rng."),
            new ForbiddenPattern("Guid", @"\bGuid\b", "Kennungen sind fortlaufende int-Zahlen."),
            new ForbiddenPattern("Threads", @"\bThread(?:Pool|ing)?\b|\bTask\s*\.|\bParallel\s*\.", "Der Kern rechnet alles nacheinander."),
            new ForbiddenPattern("Console", @"\bConsole\s*\.", "Melde Wichtiges als SimEvent.")
        };

        /// <summary>Hier beginnen die Zufallsströme. Überall sonst käme ein zweiter Strom neben denen des FloorContext heraus.</summary>
        public static readonly IReadOnlyList<string> RngSources = new[]
        {
            "Assets/NeonFrost/Core/Math/Rng.cs",
            "Assets/NeonFrost/Core/Systems/FloorContext.cs",
            "Assets/NeonFrost/Core/Api/GameSession.cs"
        };

        private static readonly ForbiddenPattern NewRng = new ForbiddenPattern("neuer Zufallsstrom", @"\bnew\s+Rng\s*\(",
            "Nimm c.Combat, c.Loot, c.Ai, c.World oder c.Outfit, sonst ist kein Lauf wiederholbar.");

        private static readonly ForbiddenPattern[] OutsideContent =
        {
            new ForbiddenPattern("System.IO", @"\bSystem\s*\.\s*IO\b", FileRemedy),
            new ForbiddenPattern("File", @"\b(?:File|Directory)\s*\.", FileRemedy),
            new ForbiddenPattern("catch", @"\bcatch\b", "Lass die Ausnahme durch: Der Kern verschweigt keine Fehler.")
        };

        public string Id => "A6";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || file.Layer != Layer.Core)
                {
                    continue;
                }

                var patterns = new List<ForbiddenPattern>(Everywhere);
                if (!file.Path.StartsWith(ContentFolder, StringComparison.Ordinal))
                {
                    patterns.AddRange(OutsideContent);
                }

                if (!Contains(RngSources, file.Path))
                {
                    patterns.Add(NewRng);
                }

                foreach (ForbiddenPattern pattern in patterns)
                {
                    foreach (Finding finding in pattern.Find(Id, "im Kern verboten", file))
                    {
                        yield return finding;
                    }
                }
            }
        }

        private static bool Contains(IReadOnlyList<string> paths, string path)
        {
            foreach (string allowed in paths)
            {
                if (string.Equals(allowed, path, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
