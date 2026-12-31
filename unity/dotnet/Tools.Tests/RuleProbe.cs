using System.Linq;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Rules;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Lässt eine Regel über erfundene Dateien laufen.</summary>
    internal static class RuleProbe
    {
        public static Finding[] Check(IRule rule, params (string Path, string Text)[] files)
        {
            return rule.Check(new SourceSet(files.Select(file => new SourceFile(file.Path, file.Text)).ToList())).ToArray();
        }
    }
}
