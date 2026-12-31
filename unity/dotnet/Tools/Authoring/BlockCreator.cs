using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NeonFrost.Core.Registry;
using NeonFrost.Tools.Rules;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>Legt einen Baustein an: C#-Datei, Zeile in der Registry und ein Test, der rot bleibt, bis er geschrieben ist.</summary>
    internal static class BlockCreator
    {
        private static readonly Regex ClassName = new Regex("^[A-Z][a-z0-9]+(?:[A-Z][a-z0-9]+)*$", RegexOptions.CultureInvariant);
        private static readonly Regex Chain = new Regex(@"\breturn\s+new\s+BlockRegistry\s*<", RegexOptions.CultureInvariant);

        public static int Run(string familyKey, string name, ToolContext context)
        {
            BlockFolder family = Find(familyKey);
            if (family == null)
            {
                context.Out.WriteLine("Die Familie \"" + familyKey + "\" gibt es nicht. Erlaubt: " + FamilyNames() + ".");
                return 2;
            }

            if (!ClassName.IsMatch(name))
            {
                context.Out.WriteLine("\"" + name + "\" geht nicht als Name. Englisch, jedes Wort groß, ohne Unterstrich: PoisonCloud.");
                return 2;
            }

            string className = family.Suffix.Length > 0 && !name.EndsWith(family.Suffix, StringComparison.Ordinal)
                ? name + family.Suffix
                : name;
            string typeName = TypeNameOf(className, family);
            string blockPath = family.FullFolder + className + ".cs";
            string testPath = "dotnet/Core.Tests/" + family.Folder + "/" + className + "Tests.cs";
            if (typeName.Length == 0 || IsTaken(className, typeName, family, context))
            {
                context.Out.WriteLine("\"" + name + "\" ist schon vergeben oder besteht nur aus dem Namen der Familie. "
                    + "Wähle einen anderen.");
                return 2;
            }

            string registryFile = Path.Combine(context.UnityRoot, family.RegistryPath);
            string line = ".Register(\"" + typeName + "\", r => new " + className + "(r))";
            string registry = AddLine(File.ReadAllText(registryFile), line);
            if (registry == null)
            {
                context.Out.WriteLine(family.RegistryPath + " ist anders aufgebaut als erwartet; es wurde nichts geändert.");
                context.Out.WriteLine("Trage dort von Hand ein: " + line);
                return 1;
            }

            Write(context, blockPath, BlockTemplates.Block(family, className));
            Write(context, testPath, BlockTemplates.Test(family, className));
            File.WriteAllText(registryFile, registry, new UTF8Encoding(false));
            WriteSteps(family, className, typeName, blockPath, testPath, context);
            return 0;
        }

        public static string FamilyNames()
        {
            var names = new List<string>();
            foreach (BlockFolder family in BlockFolders.All)
            {
                names.Add(family.Key);
            }

            return string.Join(", ", names);
        }

        /// <summary>MeleeArcAttack wird melee_arc: Die Endung der Familie fehlt im Typnamen.</summary>
        public static string TypeNameOf(string className, BlockFolder family)
        {
            string core = family.Suffix.Length > 0 && className.EndsWith(family.Suffix, StringComparison.Ordinal)
                ? className.Substring(0, className.Length - family.Suffix.Length)
                : className;
            var result = new StringBuilder();
            for (int i = 0; i < core.Length; i++)
            {
                if (char.IsUpper(core[i]) && i > 0)
                {
                    result.Append('_');
                }

                result.Append(char.ToLowerInvariant(core[i]));
            }

            return result.ToString();
        }

        /// <summary>Hängt die Zeile an die Kette "return new BlockRegistry...;" an; null, wenn es diese Kette nicht gibt.</summary>
        public static string AddLine(string registry, string line)
        {
            string code = SourceMask.Hide(registry);
            Match chain = Chain.Match(code);
            int end = chain.Success ? code.IndexOf(';', chain.Index) : -1;
            string newLine = registry.Contains("\r\n") ? "\r\n" : "\n";
            return end < 0 ? null : registry.Insert(end, newLine + "                " + line);
        }

        private static BlockFolder Find(string key)
        {
            foreach (BlockFolder family in BlockFolders.All)
            {
                if (family.Key == key)
                {
                    return family;
                }
            }

            return null;
        }

        // Klassennamen müssen im ganzen Kern frei sein, sonst verwechselt der Compiler (und jeder Leser) die beiden.
        private static bool IsTaken(string className, string typeName, BlockFolder family, ToolContext context)
        {
            string core = Path.Combine(context.UnityRoot, BlockFolders.Core);
            string registry = File.ReadAllText(Path.Combine(context.UnityRoot, family.RegistryPath));
            return Directory.GetFiles(core, className + ".cs", SearchOption.AllDirectories).Length > 0
                || registry.Contains("\"" + typeName + "\"");
        }

        private static void Write(ToolContext context, string path, string text)
        {
            string file = Path.Combine(context.UnityRoot, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, text, new UTF8Encoding(false));
        }

        private static void WriteSteps(BlockFolder family, string className, string typeName, string blockPath, string testPath,
            ToolContext context)
        {
            context.Out.WriteLine("Angelegt: " + blockPath);
            context.Out.WriteLine("Angelegt: " + testPath);
            context.Out.WriteLine("Eingetragen in " + family.RegistryPath + " als \"" + typeName + "\"");
            context.Out.WriteLine();
            context.Out.WriteLine("Nächste Schritte:");
            int number = 1;
            if (IsPlanned(family, typeName))
            {
                context.Out.WriteLine(number++ + ". \"" + typeName + "\" war schon geplant. Suche es in "
                    + "Core/Defs/Blocks/Planned*.cs, übernimm "
                    + "dessen Felder mit Namen und Grenzen in den Konstruktor und lösche dort den Eintrag.");
            }

            context.Out.WriteLine(number++ + ". Schreibe zuerst den Test: was merkt ein Bruder im Spiel? Bis dahin "
                + "meldet PRUEFEN.bat FEHLER.");
            context.Out.WriteLine(number++ + ". Programmiere " + className + ". Zahlen kommen im Konstruktor aus "
                + "r.Float(...), nie in den Code.");
            context.Out.WriteLine(number++ + ". Benutze ihn in einer Inhaltsdatei: { \"type\": \"" + typeName + "\", ... }");
            context.Out.WriteLine(number++ + ". Feldliste erneuern: dotnet run --project dotnet/Tools -- fields");
            context.Out.WriteLine(number + ". PRUEFEN.bat - die letzte Zeile darf nicht mit FEHLER beginnen.");
            context.Out.WriteLine("Ausführlich: rezepte/baustein.md");
        }

        private static bool IsPlanned(BlockFolder family, string typeName)
        {
            foreach (Core.Defs.Blocks.BlockFamily candidate in Enum.GetValues(typeof(Core.Defs.Blocks.BlockFamily)))
            {
                if (Core.Defs.Blocks.BlockFamilyNames.Of(candidate) == family.GermanName)
                {
                    return new List<string>(new GameBlocks().TypeNames(candidate)).Contains(typeName);
                }
            }

            return false;
        }
    }
}
