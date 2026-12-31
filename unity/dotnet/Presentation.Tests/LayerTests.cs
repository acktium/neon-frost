using System.Linq;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft an der gebauten Assembly, dass Presentation nur den Kern und die Standardbibliothek kennt (A1).</summary>
    public sealed class LayerTests
    {
        [Test]
        public void PresentationReferencesOnlyCore()
        {
            string[] allowed = { "netstandard", "NeonFrost.Core" };
            Assert.That(typeof(AssemblyMarker).Assembly.GetReferencedAssemblies().Select(name => name.Name), Is.SubsetOf(allowed));
        }
    }
}
