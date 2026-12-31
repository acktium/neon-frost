using NeonFrost.Tools.Rules;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft, dass Kommentare und Zeichenketten verschwinden, Code und Fundstellen aber bleiben.</summary>
    public sealed class SourceMaskTests
    {
        [TestCase("a // weg\nb", "a       \nb")]
        [TestCase("a /* weg\n weg */ b", "a       \n        b")]
        [TestCase("f(\"x\\\"y\") + g", "f(      ) + g")]
        [TestCase("f(@\"x\"\"\\\") + g", "f(       ) + g")]
        [TestCase("c = '\"'; d", "c =    ; d")]
        [TestCase("c = '\\''; d", "c =     ; d")]
        [TestCase("$\"a{b(\"c\")}d{{e}}\" + f", "    b(   )         + f")]
        [TestCase("$\"{x:0.0}\" + f", "   x       + f")]
        [TestCase("$@\"{x}\\\" + f", "    x    + f")]
        [TestCase("$\"{(a ? b : c)}\" + f", "   (a ? b : c)   + f")]
        [TestCase("a \"offen\nb", "a       \nb")]
        public void Hides(string code, string expected)
        {
            Assert.AreEqual(expected, SourceMask.Hide(code));
        }
    }
}
