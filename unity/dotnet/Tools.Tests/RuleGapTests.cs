using NeonFrost.Tools.Check;
using NeonFrost.Tools.Rules;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Hält Umwege fest, die die Leitplanken früher nicht bemerkt haben.</summary>
    public sealed class RuleGapTests
    {
        private const string Core = "Assets/NeonFrost/Core/";

        [TestCase("private int x; public int X { get => x; set => x = value; }", 1)]
        [TestCase("public int X = 3;", 1)]
        [TestCase("public int X, Y;", 1)]
        [TestCase("public readonly List<int> X = new List<int>();", 1)]
        [TestCase("public System.Collections.Generic.List<int> X => x;", 1)]
        [TestCase("public readonly int[] X = new int[3];", 1)]
        [TestCase("public int X => 3; public bool Is(int a, int b = 2) { return a == b; }", 0)]
        public void ModelStaysReadOnlyFromOutside(string text, int expected)
        {
            Assert.AreEqual(expected, RuleProbe.Check(new ModelAccessRule(), (Core + "Model/Probe.cs", text)).Length);
        }

        [TestCase("class Actor { void Hurt() { Health -= 1f; } }", 1)]
        [TestCase("class Actor { void Block() { int a; Shield++; } }", 1)]
        [TestCase("class Actor { public float Health { get; internal set; } bool Is => Health == 0f; }", 0)]
        public void ModelDoesNotChangeItself(string text, int expected)
        {
            Assert.AreEqual(expected, RuleProbe.Check(new StateWriterRule(), (Core + "Model/Probe.cs", text)).Length);
        }

        [Test]
        public void NewRandomStreamsStartOnlyWhereTheyAreNamed()
        {
            const string text = "class A { void F() { var r = new Rng(1UL, 2UL); } }";
            Assert.AreEqual(1, RuleProbe.Check(new CorePurityRule(), (Core + "Services/Probe.cs", text)).Length);
            Assert.AreEqual(0, RuleProbe.Check(new CorePurityRule(), (CorePurityRule.RngSources[0], text)).Length);
        }

        [TestCase("Assets/NeonFrost/Core/Services/Probe.cs", 1)]
        [TestCase("Assets/NeonFrost/Presentation/Hud/Probe.cs", 1)]
        [TestCase("dotnet/Core.Tests/Probe.cs", 0)]
        public void LinqStaysOutOfTheGame(string path, int expected)
        {
            Assert.AreEqual(expected, RuleProbe.Check(new LanguageRule(), (path, "using System.Linq;")).Length);
        }

        [TestCase("Services", 1)]
        [TestCase("World", 1)]
        [TestCase("Interactions", 1)]
        [TestCase("HitEffects", 1)]
        [TestCase("Math", 0)]
        public void BalanceNumbersAreFoundInEveryRuleFolder(string folder, int expected)
        {
            const string text = "class A { float F() { return 17f; } }";
            Assert.AreEqual(expected, RuleProbe.Check(new MagicNumberRule(), (Core + folder + "/Probe.cs", text)).Length);
        }

        [TestCase("Assets/NeonFrost/Core/Brains/Probe.cs", "PauseSeconds", 1)]
        [TestCase("Assets/NeonFrost/Core/Mods/Probe.cs", "SlipChance", 1)]
        [TestCase("Assets/NeonFrost/Core/Brains/Probe.cs", "EdgePx", 0)]
        [TestCase("Assets/NeonFrost/Core/World/Probe.cs", "PauseSeconds", 0)]
        [TestCase("Assets/NeonFrost/Presentation/Hud/Probe.cs", "BannerSeconds", 1)]
        [TestCase("Assets/NeonFrost/Presentation/Hud/Probe.cs", "BannerFadeSeconds", 0)]
        [TestCase("Assets/NeonFrost/Presentation/Menu/Probe.cs", "LockSeconds", 0)]
        public void BehaviorNumbersMayNotHideInConstants(string path, string name, int expected)
        {
            string text = "class A\n{\n    // Begründet, aber trotzdem Verhalten.\n    const float " + name + " = 0.3f;\n}";
            Assert.AreEqual(expected, RuleProbe.Check(new BehaviorConstantRule(), (path, text)).Length);
        }

        [TestCase("Services", 1)]
        [TestCase("Brains", 1)]
        [TestCase("Content", 0)]
        public void UnorderedLoopsAreFoundOutsideOfSystems(string folder, int expected)
        {
            const string text = "class A { Dictionary<int, int> byId; void F() { foreach (var pair in byId) { } } }";
            Assert.AreEqual(expected, RuleProbe.Check(new UnorderedLoopRule(), (Core + folder + "/Probe.cs", text)).Length);
        }

        [Test]
        public void ALocalSetDoesNotMakeListsOfTheSameNameSuspicious()
        {
            Assert.AreEqual(0, RuleProbe.Check(new UnorderedLoopRule(),
                (Core + "Run/A.cs", "class A { void F() { var seen = new HashSet<int>(); } }"),
                (Core + "Run/B.cs", "class B { List<int> seen; void F() { foreach (int id in seen) { } } }")).Length);
        }

        [TestCase("CS0246", "Der Typ- oder Namespacename \"UnityEngine\" wurde nicht gefunden.", true)]
        [TestCase("CS0234", "The type or namespace name 'Presentation' does not exist in the namespace 'NeonFrost'", true)]
        [TestCase("CS0246", "Der Typ- oder Namespacename \"Lst\" wurde nicht gefunden.", false)]
        public void AForbiddenLayerIsNamedInsteadOfAMissingUsing(string id, string message, bool isLayer)
        {
            Assert.AreEqual(isLayer, CompilerHints.For(id, message).Contains("A1"));
        }

        [TestCase("Object.FindObjectOfType<Camera>();")]
        [TestCase("FindAnyObjectByType<Camera>();")]
        public void HostDoesNotSearchTheScene(string text)
        {
            Assert.AreEqual(1, RuleProbe.Check(new HostRule(), ("Assets/NeonFrost/Host/Probe.cs", text)).Length);
        }
    }
}
