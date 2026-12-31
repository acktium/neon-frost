using System.Linq;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Rules;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft A7, A9 und A10 mit je einem Beispiel, das gemeldet werden muss, und einem, das in Ordnung ist.</summary>
    public sealed class BlockRuleTests
    {
        private const string Folder = "Assets/NeonFrost/Core/HitEffects/";
        private const string Base = "internal abstract class HitEffect { public abstract void Apply(); }";
        private const string Registry = "static class HitEffectRegistry { void A() { R(\"stun\", r => new Stun(r)); } }";

        private static Finding[] CheckBlock(IRule rule, string block, string registry = Registry)
        {
            return RuleProbe.Check(rule, (Folder + "HitEffect.cs", Base), (Folder + "HitEffectRegistry.cs", registry),
                (Folder + "Stun.cs", block));
        }

        [TestCase("sealed class Stun : HitEffect { private readonly float seconds; public Stun(R r) { seconds = 1f; } }", 0)]
        [TestCase("sealed class Stun : HitEffect { private const int Max = 3; public float X => 1f; public override "
            + "void Apply() { int a; } }", 0)]
        [TestCase("sealed class Stun : HitEffect { private readonly IReadOnlyList<string> items; }", 0)]
        [TestCase("sealed class Stun : HitEffect { private float seconds; }", 1)]
        [TestCase("sealed class Stun : HitEffect { private int count = 0; public override void Apply() { count++; } }", 1)]
        [TestCase("sealed class Stun : HitEffect { public float Left { get; private set; } }", 1)]
        [TestCase("sealed class Stun : HitEffect { private readonly List<int> seen = new List<int> { 1 }; }", 1)]
        [TestCase("sealed class Stun : HitEffect { private readonly int[] seen = { 1, 2 }; }", 1)]
        public void BlocksRememberNothing(string block, int expected)
        {
            Assert.AreEqual(expected, CheckBlock(new BlockRule(), block).Length);
        }

        [Test]
        public void UnregisteredBlockIsNamedWithTheMissingLine()
        {
            Finding finding = CheckBlock(new BlockRule(), "sealed class Stun : HitEffect { }", "static class "
                + "HitEffectRegistry { }").Single();
            Assert.That(finding.Remedy, Does.Contain(Folder + "HitEffectRegistry.cs").And.Contain("new Stun(r)"));
        }

        [Test]
        public void BlockBehindAnAbstractClassAndInAForeignFileIsFound()
        {
            const string block = "abstract class Timed : HitEffect { } sealed class Burn : Timed { }";
            Finding[] findings = CheckBlock(new BlockRule(), block, "");
            Assert.That(findings.Select(finding => finding.Title), Is.EquivalentTo(new[]
            {
                "Baustein nicht eingetragen", "Baustein ohne eigene Datei"
            }));
        }

        [TestCase("new Burn(r);", 1)]
        [TestCase("if (effect is Burn) { }", 1)]
        [TestCase("Burn.Start(c);", 1)]
        [TestCase("var x = (Burn)effect;", 1)]
        [TestCase("StatusService.Start(c, StatusKind.Burn); HitFlags.Burn.ToString(); // new Burn(", 0)]
        [TestCase("ZoneService.Burn(c, 3);", 0)]
        public void BlocksDoNotKnowEachOther(string body, int expected)
        {
            Finding[] findings = RuleProbe.Check(new BlockNeighborRule(), (Folder + "HitEffect.cs", Base),
                (Folder + "Burn.cs", "sealed class Burn : HitEffect { }"),
                (Folder + "Stun.cs", "sealed class Stun : HitEffect { void Apply() { " + body + " } }"));
            Assert.AreEqual(expected, findings.Length);
        }

        [TestCase("float x = 0f; int i = 1; float y = 0.5f * 2f; int s = -1;", 0)]
        [TestCase("npc.Speed = 260f;", 1)]
        [TestCase("float x = .25f; double y = 1e-3; int z = 0x1F;", 3)]
        [TestCase("// Sicherheitsabstand in Pixeln.\nconst float GapPx = 3f;\nconst float OtherPx = 4f;", 0)]
        [TestCase("const float GapPx = 3f; // Abstand in Pixeln", 0)]
        [TestCase("int a;\nconst float GapPx = 3f;", 1)]
        [TestCase("seconds = r.Float(\"seconds\", 0.1f, 5f, \"Dauer\"); n = r.IntOr(\"n\", 3, 9, 4, \"Zahl\");", 0)]
        [TestCase("enum Stream { Loot = 2, Combat = 3 }", 0)]
        [TestCase("float degrees = angle * 180f / MathUtil.Pi;", 0)]
        [TestCase("Vec2 a = b.Item3; // 77\nstring s = \"99\";", 0)]
        public void NumbersBelongIntoContent(string text, int expected)
        {
            Assert.AreEqual(expected, RuleProbe.Check(new MagicNumberRule(), (Folder + "Stun.cs", text)).Length);
            Assert.AreEqual(expected, RuleProbe.Check(new MagicNumberRule(), ("Assets/NeonFrost/Core/Systems/A.cs", text)).Length);
            Assert.AreEqual(0, RuleProbe.Check(new MagicNumberRule(), ("Assets/NeonFrost/Core/Defs/A.cs", text)).Length);
        }
    }
}
