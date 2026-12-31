using System.Linq;
using NeonFrost.Core.Math;
using NUnit.Framework;

namespace NeonFrost.Core.Tests
{
    /// <summary>Prüft an der gebauten Assembly, dass der Kern nichts außer der Standardbibliothek kennt (A1).</summary>
    public sealed class LayerTests
    {
        [Test]
        public void CoreReferencesOnlyTheStandardLibrary()
        {
            Assert.That(typeof(Vec2).Assembly.GetReferencedAssemblies().Select(name => name.Name), Is.EqualTo(new[] { "netstandard" }));
        }
    }
}
