using System.IO;
using System.Linq;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Content
{
    /// <summary>Prüft, dass jeder Spruch jemanden hat, der ihn sagt: Ein Text, den niemand hört, ist ein leeres Versprechen.</summary>
    public sealed class BarkReaderTests
    {
        [Test]
        public void EveryGroupOfBarksHasASpeaker()
        {
            string code = string.Join("\n", Directory.GetFiles(Path.Combine(RealContent.UnityRoot, "Assets", "NeonFrost", "Core"), "*.cs",
                SearchOption.AllDirectories).Select(File.ReadAllText));
            string[] silent = TestContent.Real.Texts.Keys.Where(key => key.StartsWith("barks.", System.StringComparison.Ordinal))
                .Where(key => !TestContent.Real.Enemies.All.Any((EnemyDef enemy) => enemy.Barks == key)
                    && !code.Contains("\"" + key + "\""))
                .ToArray();
            Assert.That(silent, Is.Empty);
        }
    }
}
