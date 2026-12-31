using System;
using System.Collections.Generic;
using System.Text;
using NeonFrost.Tools.Rules;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>
    /// Schreibt den Anfang einer Baustein-Klasse und ihres Tests. Ändert sich eine Basisklasse, ändert sich hier ihr Rumpf.
    /// </summary>
    internal static class BlockTemplates
    {
        private const string Empty = "        {\n            // Hier kommt hin, was geschieht. Nur über Dienste "
            + "(Core/Services).\n        }\n";
        private const string Refusal =
            "        public override string Refusal(FloorState floor, Player player)\n        {\n"
            + "            // null heißt: es wirkt. Sonst der Textschlüssel des Grundes, zum Beispiel \"notices.…\".\n"
            + "            return null;\n        }\n\n"
            + "        public override void Execute(FloorContext c, Player player)\n" + Empty;

        // Ein Namensraum ...Tests.Brains würde NeonFrost.Core.Brains für alle anderen Tests verdecken.
        private const string TestNamespace = "NeonFrost.Core.Tests.Blocks";

        /// <summary>Rumpf je Familie: alles, was die Basisklasse verlangt.</summary>
        private static readonly IReadOnlyDictionary<string, string> Members = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            {
                "attack",
                "        public override float RangePx => rangePx;\n\n"
                + "        public override AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds,\n"
                + "            float lockSeconds)\n        {\n"
                + "            // Sieh dir ProjectileAttack oder MeleeArcAttack an: Form, Länge und Breite der Ansage.\n"
                + "            throw new System.NotSupportedException(\"" + "NAME hat noch keine Ansage für Gegner.\");\n        }\n\n"
                + "        public override void Execute(FloorContext c, in AttackUse use)\n" + Empty
            },
            { "hit_effect", "        public override void Apply(FloorContext c, in HitEffectInput input)\n" + Empty },
            { "ability", Refusal },
            { "item_use", Refusal },
            {
                "objective",
                "        public override void Step(FloorContext c, Objective objective)\n" + Empty + "\n"
                + "        public override bool TryFindGoal(FloorState floor, Objective objective, out Vec2 pos)\n        {\n"
                + "            // Wohin der Wegweiser zeigt; false, solange es kein Ziel gibt.\n"
                + "            pos = Vec2.Zero;\n            return false;\n        }\n"
            },
            {
                "brain",
                "        public override void Think(FloorContext c, Npc npc)\n        {\n"
                + "            // Setze npc.Brain.WantedVelocity und npc.Facing. Angriffe nur mit Recht vom AttackDirector.\n        }\n"
            },
            {
                "boss_attack",
                "        public override float AnnounceSeconds => announceSeconds;\n"
                + "        public override float RecoverySeconds => recoverySeconds;\n\n"
                + "        public override void Announce(FloorContext c, Npc boss, Player target)\n        {\n"
                + "            // Lege die sichtbare Ansage an: Der Treffer muss später genau diese Fläche benutzen.\n        }\n\n"
                + "        public override bool Step(FloorContext c, Npc boss)\n        {\n"
                + "            // true, sobald der Angriff vorbei ist.\n            return true;\n        }\n"
            },
            {
                "passive",
                "        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)\n        {\n"
                + "            // Verändert einen Wert, zum Beispiel: sheet.Multiply(StatSourceKind.Permanent, slot.SourceName, factor);\n"
                + "            // Andere Haken (Treffer, Tötung, jeder Schritt) stehen in Passive.cs.\n        }\n"
            }
        };

        private static readonly IReadOnlyDictionary<string, string> Fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "attack", "rangePx|50f, 1000f, \"Reichweite\"" },
            { "hit_effect", "seconds|0.1f, 10f, \"Dauer der Wirkung\"" },
            { "ability", "seconds|0.1f, 10f, \"Dauer der Wirkung\"" },
            { "item_use", "seconds|0.1f, 10f, \"Dauer der Wirkung\"" },
            { "objective", "" },
            { "brain", "" },
            {
                "boss_attack",
                "announceSeconds|0.1f, 5f, \"sichtbare Ansage, bevor etwas geschieht\";"
                + "recoverySeconds|0f, 10f, \"Erholung danach: Der Boss steht still und ist angreifbar\""
            },
            { "passive", "factor|0.05f, 5f, \"Faktor\"" }
        };

        public static string Block(BlockFolder family, string className)
        {
            var fields = new StringBuilder();
            var reads = new StringBuilder();
            foreach (string entry in Fields[family.Key].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = entry.Split('|');
                fields.Append("        private readonly float ").Append(parts[0]).Append(";\n");
                reads.Append("            ").Append(parts[0]).Append(" = r.Float(\"").Append(parts[0]).Append("\", ").Append(parts[1])
                    .Append(");\n");
            }

            if (family.Key == "boss_attack")
            {
                reads.Insert(0, "            // Gewicht und Entfernung liest die Auswahl des Bosses; hier nur anmelden.\n"
                    + "            r.Int(\"weight\", 1, 10, \"Gewicht bei der Auswahl; derselbe Angriff kommt nie "
                        + "zweimal nacheinander\");\n"
                    + "            r.FloatOr(\"minDistancePx\", 0f, 2000f, 0f, \"kleinste Entfernung zum Ziel für diesen Angriff\");\n"
                    + "            r.FloatOr(\"maxDistancePx\", 0f, 2000f, 2000f, \"größte Entfernung zum Ziel für diesen Angriff\");\n");
            }

            return Usings(family)
                + "\nnamespace " + NamespaceOf(family) + "\n{\n"
                + "    /// <summary>Beschreibe hier in einem Satz, was dieser Baustein bewirkt.</summary>\n"
                + "    internal sealed class " + className + " : " + family.BaseName + "\n    {\n"
                + (fields.Length > 0 ? fields + "\n" : "")
                + "        public " + className + "(FieldReader r)\n        {\n" + reads + "        }\n\n"
                + Members[family.Key].Replace("NAME", className) + "    }\n}\n";
        }

        public static string Test(BlockFolder family, string className)
        {
            return "using NeonFrost.Core.Api;\nusing NeonFrost.Core.Tests.Support;\nusing NUnit.Framework;\n\n"
                + "namespace " + TestNamespace + "\n{\n"
                + "    /// <summary>Prüft, was ein Bruder von " + className + " merkt.</summary>\n"
                + "    public sealed class " + className + "Tests\n    {\n"
                + "        // Benenne die Methode nach dem, was man im Spiel merkt. Muster: dotnet/Core.Tests/Systems/ShootingTests.cs.\n"
                + "        [Test]\n        public void DescribeWhatThePlayerNotices()\n        {\n"
                + "            // A ist Kai, u ein Unbeteiligter mit viel Leben, # Wand, . Boden (alle Zeichen: Support/TestMap.cs).\n"
                + "            var world = new TestWorld(\"######\", \"#A..u#\", \"######\");\n"
                + "            world.Step();\n"
                + "            Assert.Fail(\"Dieser Test ist noch leer. Ersetze diese Zeile durch die Prüfung, was " + className
                + " bewirkt.\");\n"
                + "        }\n    }\n}\n";
        }

        private static string NamespaceOf(BlockFolder family)
        {
            return "NeonFrost.Core." + family.Folder.Replace('/', '.');
        }

        private static string Usings(BlockFolder family)
        {
            var names = new List<string> { "Content", "Model", "Systems" };
            switch (family.Key)
            {
                case "attack":
                    names.Add("Defs");
                    break;
                case "objective":
                    names.Add("Math");
                    break;
                case "passive":
                    names.Add("Services");
                    names.Remove("Systems");
                    break;
                case "hit_effect":
                    names.Remove("Model");
                    break;
            }

            names.Sort(StringComparer.Ordinal);
            var text = new StringBuilder();
            foreach (string name in names)
            {
                text.Append("using NeonFrost.Core.").Append(name).Append(";\n");
            }

            return text.ToString();
        }
    }
}
