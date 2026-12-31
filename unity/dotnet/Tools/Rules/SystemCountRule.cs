using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A13: begrenzt die Zahl der Systeme, damit die Reihenfolge überschaubar bleibt.</summary>
    internal sealed class SystemCountRule : IRule
    {
        public const int MaxSystems = 24;

        private const string SystemsFolder = "Assets/NeonFrost/Core/Systems/";
        private static readonly Regex Declared = new Regex(@"\bstatic\s+class\s+\w+System\b", RegexOptions.CultureInvariant);

        public string Id => "A13";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            int count = 0;
            foreach (SourceFile file in sources.Files)
            {
                if (file.IsCSharp && file.Path.StartsWith(SystemsFolder, StringComparison.Ordinal))
                {
                    count += Declared.Matches(file.Code).Count;
                }
            }

            if (count > MaxSystems)
            {
                yield return new Finding(Id, "zu viele Systeme", SystemsFolder + "Pipeline.cs", 0,
                    count + " Systeme, erlaubt sind " + MaxSystems, "Lege die Regel in ein vorhandenes System oder einen Baustein.");
            }
        }
    }
}
