using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A8: erlaubt catch nur in benannten Dateien und nie leer (stille Ausfälle, L-10).</summary>
    internal sealed class CatchRule : IRule
    {
        /// <summary>Die einzigen Dateien mit catch. Eine neue Zeile hier braucht einen Grund, warum der Fehler dort lösbar ist.</summary>
        public static readonly IReadOnlyList<string> AllowedFiles = new[]
        {
            "Assets/NeonFrost/Core/Content/JsonReader.cs",
            "Assets/NeonFrost/Core/Content/ContentFile.cs",
            "Assets/NeonFrost/Core/Content/ContentLoader.cs",
            "Assets/NeonFrost/Core/Content/DirectoryContentSource.cs",
            "Assets/NeonFrost/Host/Boot.cs",
            "Assets/NeonFrost/Host/GameHost.cs",
            "Assets/NeonFrost/Host/InputReader.cs",
            "Assets/NeonFrost/Host/SaveFiles.cs",
            "dotnet/Start/Program.cs",
            "dotnet/Tools/Program.cs"
        };

        private static readonly Regex Catch = new Regex(
            @"\bcatch\b\s*(?:\((?:[^()]|\([^()]*\))*\)\s*)?(?:when\s*\((?:[^()]|\((?:[^()]|\([^()]*\))*\))*\)\s*)?(?<open>\{)?",
            RegexOptions.CultureInvariant);

        public string Id => "A8";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || file.Layer == Layer.Tests)
                {
                    continue;
                }

                bool isAllowed = Contains(file.Path);
                foreach (Match match in Catch.Matches(file.Code))
                {
                    int line = file.LineAt(match.Index);
                    if (!isAllowed)
                    {
                        yield return new Finding(Id, "catch an unerlaubter Stelle", file.Path, line,
                            "Diese Datei steht nicht in der Liste.",
                            "Lass die Ausnahme durch und behebe ihre Ursache. Die Liste steht in Tools/Rules/CatchRule.cs.");
                    }

                    if (match.Groups["open"].Success
                        && string.IsNullOrWhiteSpace(CodeText.Block(file.Code, match.Groups["open"].Index)))
                    {
                        yield return new Finding(Id, "leeres catch", file.Path, line, "Der Fehler wird verschluckt.",
                            "Melde den Fehler oder lass ihn durch. Ein Kommentar allein genügt nicht.");
                    }
                }
            }
        }

        private static bool Contains(string path)
        {
            foreach (string allowed in AllowedFiles)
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
