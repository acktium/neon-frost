using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NeonFrost.Core.Content;
using NeonFrost.Tools.Authoring;
using NeonFrost.Tools.Rules;
using NUnit.Framework;

namespace NeonFrost.Tools.Tests
{
    /// <summary>Prüft Kennungen, falsche Aufrufe und die erzeugten Baustein-Dateien.</summary>
    public sealed class AuthoringTests : IDisposable
    {
        private const string Registry = "class R\n{\n    X Create()\n    {\n        return new BlockRegistry<X>(BlockFamily.X)\n"
            + "            .Register(\"stun\", r => new Stun(r));\n    }\n}\n";

        private readonly string root = Path.Combine(Path.GetTempPath(), "neonfrost-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }

        [TestCase("Gewehr", "kleine Buchstaben")]
        [TestCase("ice-rifle", "kleine Buchstaben")]
        [TestCase("ice__rifle", "kleine Buchstaben")]
        [TestCase("7up", "kleine Buchstaben")]
        [TestCase("ammo", "schon vergeben")]
        [TestCase("medkit", "gibt es schon")]
        [TestCase("ice_rifle", null)]
        public void WeaponIdIsCheckedBeforeAnythingIsWritten(string id, string expected)
        {
            string file = Path.Combine(root, "items", "medkit.json");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, "{}");
            string refusal = IdCheck.Refusal(root, ContentKindList.Find("weapon"), id);
            Assert.That(refusal, expected == null ? Is.Null : Does.Contain(expected));
        }

        [TestCase("schneegewehr", true)]
        [TestCase("ice_rifle", false)]
        [TestCase("wuerfel", true)]
        [TestCase("blue_guest", false)]
        public void GermanIdGetsAHint(string id, bool expected)
        {
            Assert.AreEqual(expected, IdCheck.GermanHint(id) != null);
        }

        [Test]
        public void NewLevelCopiesTheTemplateAndRegistersIt()
        {
            string levels = Path.Combine(root, "Content", "levels");
            string floor = Path.Combine(root, "Content", "floors", "02.json");
            string template = Path.Combine(root, "Content", "_vorlagen", "levels.json");
            foreach (string file in new[] { Path.Combine(levels, "x"), floor, template })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
            }

            File.WriteAllText(floor, "{ \"levels\": [\"e02_v01\"] }");
            File.WriteAllText(template, "{ \"floor\": 1, \"theme\": \"undercity\" }");
            File.WriteAllText(Path.Combine(levels, "e02_v01.json"), "{ \"floor\": 2, \"theme\": \"harbor\" }");
            var context = new ToolContext(root, new StringWriter());
            Assert.AreEqual(0, LevelCreator.Run("e02_v02", "", context), context.Out.ToString());
            Assert.AreEqual("{ \"levels\": [\"e02_v01\", \"e02_v02\"] }", File.ReadAllText(floor));
            Assert.AreEqual("{ \"floor\": 2, \"theme\": \"harbor\" }", File.ReadAllText(Path.Combine(levels, "e02_v02.json")));
            File.WriteAllText(floor, "{ \"stages\": [{ \"levels\": [\"e02_core_v01\"] }, { \"levels\": [\"e02_v01\"] }] }");
            Assert.AreEqual(0, LevelCreator.Run("e02_core_v02", "", context), context.Out.ToString());
            Assert.That(File.ReadAllText(floor), Does.Contain("[\"e02_core_v01\", \"e02_core_v02\"] }, { \"levels\": [\"e02_v01\"]"));
            Assert.AreEqual(2, LevelCreator.Run("e02_keller_v01", "", context), "keine solche Etage");
            Assert.AreEqual(2, LevelCreator.Run("e02_v02", "", context), "jetzt vergeben");
            Assert.AreEqual(2, LevelCreator.Run("neue_karte", "", context));
            Assert.AreEqual(2, LevelCreator.Run("e09_v01", "", context), "Ebene fehlt");
        }

        [Test]
        public void RegistryLineGoesBeforeTheEndOfTheChain()
        {
            string text = BlockCreator.AddLine(Registry, ".Register(\"poison\", r => new Poison(r))");
            Assert.That(text, Does.Contain("new Stun(r))\n                .Register(\"poison\", r => new Poison(r));"));
            Assert.That(BlockCreator.AddLine("class R { }", "x"), Is.Null);
        }

        [Test]
        public void NewBlockWritesClassRegistryAndTest()
        {
            BlockFolder family = BlockFolders.All.Single(folder => folder.Key == "hit_effect");
            string registry = Path.Combine(root, family.RegistryPath);
            Directory.CreateDirectory(Path.GetDirectoryName(registry));
            File.WriteAllText(registry, Registry);
            var output = new StringWriter();
            Assert.AreEqual(0, BlockCreator.Run("hit_effect", "PoisonCloud", new ToolContext(root, output)), output.ToString());
            Assert.That(File.ReadAllText(registry), Does.Contain("\"poison_cloud\", r => new PoisonCloud(r)"));
            Assert.That(File.Exists(Path.Combine(root, family.FullFolder, "PoisonCloud.cs")), Is.True);
            Assert.That(Directory.GetFiles(root, "PoisonCloudTests.cs", SearchOption.AllDirectories), Has.Length.EqualTo(1));
            Assert.AreEqual(2, BlockCreator.Run("hit_effect", "PoisonCloud", new ToolContext(root, output)), "jetzt vergeben");
            Assert.AreEqual(2, BlockCreator.Run("hit_effect", "poison_cloud", new ToolContext(root, output)));
            Assert.AreEqual(2, BlockCreator.Run("unknown", "Poison", new ToolContext(root, output)));
        }

        // Kommt in einer Basisklasse eine Pflichtmethode dazu, muss die Vorlage sie auch anlegen, sonst übersetzt sie nicht.
        [Test]
        public void EveryBlockTemplateCoversItsBaseClass()
        {
            foreach (BlockFolder family in BlockFolders.All)
            {
                string code = BlockTemplates.Block(family, "Probe");
                Type baseType = typeof(ContentLoader).Assembly.GetTypes().Single(type => type.IsAbstract && type.Name == family.BaseName);
                foreach (MethodInfo method in baseType.GetMethods().Where(method => method.IsAbstract))
                {
                    string name = method.IsSpecialName ? method.Name.Substring("get_".Length) : method.Name + "(";
                    Assert.That(code, Does.Contain(" " + name), family.Key + " fehlt " + name);
                }
            }
        }

        [Test]
        public void SuffixOfTheFamilyIsNotPartOfTheTypeName()
        {
            BlockFolder attack = BlockFolders.All.Single(folder => folder.Key == "attack");
            Assert.AreEqual("melee_arc", BlockCreator.TypeNameOf("MeleeArcAttack", attack));
        }
    }
}
