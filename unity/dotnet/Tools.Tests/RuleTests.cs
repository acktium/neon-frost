using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Tools.Check;
using NeonFrost.Tools.Rules;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Zeigt für jede Regel ein Beispiel, das sie melden muss, und eines, das sie in Ruhe lassen muss.</summary>
    public sealed class RuleTests
    {
        private const string Core = "Assets/NeonFrost/Core/Systems/Probe.cs";
        private const string Content = "Assets/NeonFrost/Core/Content/Probe.cs";
        private const string Host = "Assets/NeonFrost/Host/Probe.cs";

        private static Finding[] Check(IRule rule, params (string Path, string Text)[] files)
        {
            return rule.Check(new SourceSet(files.Select(file => new SourceFile(file.Path, file.Text)).ToList())).ToArray();
        }

        private static int Count(IRule rule, string path, string text)
        {
            return Check(rule, (path, text)).Length;
        }

        [TestCase("public sealed record Foo(int X);", 1)]
        [TestCase("public record struct Foo { }", 1)]
        [TestCase("public int X { get; init; }", 1)]
        [TestCase("namespace NeonFrost.Core;\nclass A { }", 1)]
        [TestCase("global using System;", 1)]
        [TestCase("public required int X;", 1)]
        [TestCase("using System.Text.Json;", 1)]
        [TestCase("var q = new PriorityQueue<int, int>();", 1)]
        [TestCase("int x = Random.Shared.Next();", 1)]
        [TestCase("namespace NeonFrost.Core\n{\n class A { int record; bool required; void Init() { record = 1; } }\n}", 0)]
        [TestCase("// record Foo(int X); global using\nstring s = \"System.Text.Json\";", 0)]
        public void Language(string text, int expected)
        {
            Assert.AreEqual(expected, Count(new LanguageRule(), Core, text));
        }

        [Test]
        public void FileSize()
        {
            var rule = new FileSizeRule();
            Assert.AreEqual(0, Count(rule, Core, Lines(300)));
            Finding warning = Check(rule, (Core, Lines(400))).Single();
            Assert.That(warning.IsWarning, Is.True);
            Finding error = Check(rule, (Core, Lines(401))).Single();
            Assert.That(error.IsWarning, Is.False);
            Assert.AreEqual(0, Count(rule, "docs/lang.md", Lines(900)));
        }

        [TestCase(140, 0)]
        [TestCase(141, 1)]
        public void LineLength(int length, int expected)
        {
            Finding[] findings = Check(new FileSizeRule(), (Core, "int a;\r\n" + new string('ä', length) + "\r\n"));
            Assert.AreEqual(expected, findings.Length);
            Assert.That(findings.All(finding => finding.Line == 2), Is.True);
        }

        [TestCase("public partial class A { }", 1)]
        [TestCase("  #region Dinge\n  #endregion", 1)]
        [TestCase("int partial = 1; // partial class", 0)]
        public void HiddenLength(string text, int expected)
        {
            Assert.AreEqual(expected, Count(new FileSizeRule(), Core, text));
        }

        [TestCase("private static int count;", 1)]
        [TestCase("static int count = 3;", 1)]
        [TestCase("public static int Count { get; private set; }", 1)]
        [TestCase("private static readonly List<int> cache = new List<int>();", 1)]
        [TestCase("static readonly System.Collections.Generic.Dictionary<int, int> map = Make();", 1)]
        [TestCase("public static event Action Changed;", 1)]
        [TestCase("private static readonly float[] Steps = { 1f, 2f };", 1)]
        [TestCase("private static readonly IReadOnlyList<float[]> Steps = new[] { new[] { 1f } };", 0)]
        [TestCase("private static readonly IReadOnlyList<int> List = new[] { 1 };", 0)]
        [TestCase("public static class A { private const int X = 1; }", 0)]
        [TestCase("public static int Twice(int x = 2) { int y = x; return y; }", 0)]
        [TestCase("public static Vec2 Zero => new Vec2(0f, 0f);", 0)]
        [TestCase("public static bool operator ==(Vec2 a, Vec2 b) => true;", 0)]
        [TestCase("public static int One { get { return 1; } }", 0)]
        [TestCase("using static System.MathF;", 0)]
        [TestCase("int x; // static int y;", 0)]
        public void StaticState(string text, int expected)
        {
            Assert.AreEqual(expected, Count(new StaticStateRule(), Core, text));
            Assert.AreEqual(0, Count(new StaticStateRule(), "dotnet/Tools/Probe.cs", text));
        }

        [TestCase("public int Health { get; set; }", 1)]
        [TestCase("public List<int> Ids { get; } = new List<int>();", 1)]
        [TestCase("public float[] Costs { get; }", 1)]
        [TestCase("public float Speed;", 1)]
        [TestCase("public IList<int> Ids { get; }", 1)]
        [TestCase("public int Health { get { return h; } set { h = value; } }", 1)]
        [TestCase("public int Health { get; protected set; }", 1)]
        [TestCase("public int Health { get; internal set; }", 0)]
        [TestCase("internal List<int> IdList { get; } = new List<int>(); public IReadOnlyList<int> Ids => IdList;", 0)]
        [TestCase("public readonly Vec2 Pos; public const int Count = 2;", 0)]
        public void ModelAccess(string text, int expected)
        {
            Assert.AreEqual(expected, Count(new ModelAccessRule(), "Assets/NeonFrost/Core/Model/Probe.cs", text));
            Assert.AreEqual(0, Count(new ModelAccessRule(), "Assets/NeonFrost/Presentation/Probe.cs", text));
        }

        [TestCase("npc.Health -= 3f;", 1)]
        [TestCase("player.Shield = 0f;", 1)]
        [TestCase("c.Floor.Players[0].Pos = next;", 1)]
        [TestCase("npc.PrevPos = npc.Pos;", 1)]
        [TestCase("npc.Health--; Lower(ref player.Shield);", 2)]
        [TestCase("Zone fire = Make(); fire.Pos = next;", 0)]
        [TestCase("Npc fire = Make(); fire.Pos = next;", 1)]
        [TestCase("projectile.Pos = next; pickup.PrevPos = pickup.Pos;", 0)]
        [TestCase("if (npc.Health == 0f || npc.Pos != next) { float left = npc.Health; }", 0)]
        public void StateWriters(string text, int expected)
        {
            Assert.AreEqual(expected, Count(new StateWriterRule(), Core, text));
            Assert.AreEqual(0, Count(new StateWriterRule(), StateWriterRule.HealthWriters[0], "npc.Health -= 3f;"));
        }

        [Test]
        public void SystemCount()
        {
            (string, string)[] files = Enumerable.Range(0, 25)
                .Select(i => ("Assets/NeonFrost/Core/Systems/S" + i + "System.cs", "internal static class S" + i + "System { }")).ToArray();
            Assert.AreEqual(1, Check(new SystemCountRule(), files).Length);
            Assert.AreEqual(0, Check(new SystemCountRule(), files.Take(24).ToArray()).Length);
        }

        [TestCase("var t = DateTime.Now;")]
        [TestCase("var r = new System.Random(3);")]
        [TestCase("var r = new Random(3);")]
        [TestCase("var g = Guid.NewGuid();")]
        [TestCase("Stopwatch watch;")]
        [TestCase("var s = File.ReadAllText(p);")]
        [TestCase("Thread.Sleep(1);")]
        [TestCase("Console.WriteLine(1);")]
        [TestCase("try { A(); } catch (Exception e) { throw; }")]
        [TestCase("string s = $\"Zeit {DateTime.Now:HH}\";")]
        public void CorePurity(string text)
        {
            Assert.AreEqual(1, Count(new CorePurityRule(), Core, text));
            Assert.AreEqual(0, Count(new CorePurityRule(), Host, text));
        }

        [Test]
        public void CorePurityAllowsOrdinaryCodeAndFilesInContent()
        {
            Assert.AreEqual(0, Count(new CorePurityRule(), Core,
                "// File. und catch\nRng random = c.Combat; string s = \"Console.\"; profile.Load();"));
            Assert.AreEqual(0, Count(new CorePurityRule(), Content,
                "using System.IO; try { File.Open(p); } catch (IOException e) { throw; }"));
            Assert.AreEqual(1, Count(new CorePurityRule(), Content, "var t = DateTime.Now;"));
        }

        [Test]
        public void Catch()
        {
            string allowed = CatchRule.AllowedFiles[0];
            Assert.AreEqual(0, Count(new CatchRule(), allowed, "try { } catch (Exception e) when (Is(e)) { Report(e); }"));
            Assert.AreEqual(1, Count(new CatchRule(), allowed, "try { } catch (Exception) { /* egal */ }"));
            Assert.AreEqual(1, Count(new CatchRule(), allowed, "try { } catch { }"));
            Assert.AreEqual(1, Count(new CatchRule(), Host, "try { } catch (Exception e) { Report(e); }"));
            Assert.AreEqual(2, Count(new CatchRule(), Host, "try { } catch { }"));
            Assert.AreEqual(0, Count(new CatchRule(), Host, "// catch { }\nstring s = \"catch { }\";"));
        }

        [TestCase("foreach (var pair in byId) { }", 1)]
        [TestCase("foreach (Npc npc in floor.byId.Values) { }", 1)]
        [TestCase("foreach (var (key, value) in byId) { }", 1)]
        [TestCase("var seen = new HashSet<int>(); foreach (int id in seen) { }", 1)]
        [TestCase("foreach (Npc npc in floor.Npcs) { }", 0)]
        [TestCase("foreach (int id in Sorted(byId)) { }", 0)]
        public void UnorderedLoop(string loop, int expected)
        {
            const string model = "Dictionary<int, List<Npc>> byId; List<Npc> Npcs;";
            Assert.AreEqual(expected, Check(new UnorderedLoopRule(), ("Assets/NeonFrost/Core/Model/M.cs", model), (Core, loop)).Length);
            Assert.AreEqual(0, Check(new UnorderedLoopRule(), (Host, model + loop)).Length);
        }

        [TestCase("GameObject.Find(\"x\");", 1)]
        [TestCase("go.SendMessage(\"x\");", 1)]
        [TestCase("Input.GetKey(KeyCode.A);", 1)]
        [TestCase("Time.timeScale = 0f;", 1)]
        [TestCase("async void Load() { }", 1)]
        [TestCase("void Update() { } void LateUpdate() { }", 1)]
        [TestCase("var s = Shader.Find(\"x\"); Use(s);", 1)]
        [TestCase("var s = Shader.Find(\"x\"); if (s == null) { Fail(); }", 0)]
        [TestCase("void Update() { app.Update(input, Time.unscaledDeltaTime); }", 0)]
        public void HostLimits(string text, int expected)
        {
            Assert.AreEqual(expected, Count(new HostRule(), Host, text));
            Assert.AreEqual(0, Count(new HostRule(), Core, text));
        }

        [Test]
        public void HostSize()
        {
            (string, string)[] files = Enumerable.Range(0, 9).Select(i => ("Assets/NeonFrost/Host/F" + i + ".cs", Lines(360))).ToArray();
            Assert.AreEqual(1, Check(new HostRule(), files).Length);
            Assert.AreEqual(0, Check(new HostRule(), files.Take(8).ToArray()).Length);
        }

        [Test]
        public void Privacy()
        {
            // Zusammengesetzt, damit diese Datei selbst sauber bleibt.
            string windows = "C:\\" + "Users" + "\\jemand\\Desktop";
            string escaped = "\"C:\\\\" + "Users" + "\\\\jemand\"";
            string linux = "/home" + "/jemand/x";
            var rule = new PrivacyRule(new[] { "Zacharias" });
            Assert.AreEqual(1, Count(rule, "docs/a.md", windows));
            Assert.AreEqual(1, Count(rule, "Content/a.json", escaped));
            Assert.AreEqual(1, Count(rule, Core, "// " + linux));
            Assert.AreEqual(1, Count(rule, "docs/a.md", "Fragen an jemand" + "@example.org"));
            Assert.AreEqual(0, Count(rule, Core, "[Test] // @name, 3 @ 5"));
            Assert.AreEqual(1, Count(rule, Core, "// frag ZACHARIAS_2"));
            Assert.AreEqual(1, Count(rule, "Content/sprites/zacharias.json", "{}"));
            Assert.AreEqual(0, Count(rule, Core, "// Zachariasse, Users, home/x, Kai und Milo"));
            Assert.AreEqual(0, Count(new PrivacyRule(Array.Empty<string>()), Core, "// Zacharias"));
            Assert.That(Check(rule, (Core, "Zacharias")).Single().Format(), Does.Not.Contain("Zacharias"));
        }

        [Test]
        public void RoundNames()
        {
            string round = "// aus Run" + "de 3";
            Assert.AreEqual(1, Count(new RoundNameRule(), Core, round));
            Assert.AreEqual(1, Count(new RoundNameRule(), Core, "void Polish" + "ing6() { }"));
            Assert.AreEqual(1, Count(new RoundNameRule(), Core, "// Besitzer" + ": Paket welt"));
            Assert.AreEqual(1, Count(new RoundNameRule(), Core, "// Lücke" + " 85"));
            Assert.AreEqual(0, Count(new RoundNameRule(), Core, "// eine Runde drehen; MathF.Round(3f)"));
            Assert.AreEqual(0, Count(new RoundNameRule(), "docs/a.md", round));
        }

        [Test]
        public void EveryRuleIsRegisteredWithItsOwnNumber()
        {
            IReadOnlyList<IRule> registered = RuleList.All(Array.Empty<string>());
            IEnumerable<Type> all = typeof(IRule).Assembly.GetTypes().Where(type => type.IsClass && typeof(IRule).IsAssignableFrom(type));
            Assert.That(registered.Select(rule => rule.GetType()), Is.EquivalentTo(all));
            Assert.That(registered.Select(rule => rule.Id), Is.Unique);
        }

        private static string Lines(int count)
        {
            return string.Concat(Enumerable.Repeat("int a;\n", count));
        }
    }
}
