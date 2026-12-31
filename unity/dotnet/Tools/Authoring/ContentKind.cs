using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>Eine kopierfertige Vorlage aus Content/_vorlagen mit dem Zusatz, der sie im Befehl "new" auswählt.</summary>
    internal sealed class ContentTemplate
    {
        public ContentTemplate(string variant, string file)
        {
            Variant = variant;
            File = file;
        }

        /// <summary>Zusatz hinter der Kennung (gun, melee); leer, wenn es nur eine Vorlage gibt.</summary>
        public string Variant { get; }

        public string File { get; }
    }

    /// <summary>Beschreibt eine Art von Inhalt für die Befehle "new" und "explain".</summary>
    internal sealed class ContentKind
    {
        public ContentKind(string name, string folder, string german, string recipe, IReadOnlyList<ContentTemplate> templates,
            params string[] steps)
        {
            Name = name;
            Folder = folder;
            German = german;
            Recipe = recipe;
            Templates = templates;
            Steps = steps;
        }

        /// <summary>Name im Befehl, englisch in der Einzahl.</summary>
        public string Name { get; }

        /// <summary>Ordner unter Content, zugleich Art in der Feldliste.</summary>
        public string Folder { get; }

        public string German { get; }

        /// <summary>Dateiname unter rezepte/ ohne Endung; leer, wenn es keines gibt.</summary>
        public string Recipe { get; }

        /// <summary>Leer: Diese Art lässt sich ansehen, aber nicht mit "new" anlegen.</summary>
        public IReadOnlyList<ContentTemplate> Templates { get; }

        /// <summary>Was nach dem Kopieren zu tun ist, damit der Inhalt im Spiel auftaucht.</summary>
        public IReadOnlyList<string> Steps { get; }
    }

    /// <summary>Kennt alle Arten von Inhalten, die man anlegen oder ansehen kann. Eine neue Art bekommt hier einen Eintrag.</summary>
    internal static class ContentKindList
    {
        private const string OwnImage = "Eigenes Bild oder eigener Klang: rezepte/bild.md und rezepte/klang.md. Bis "
            + "dahin bleibt das der Vorlage.";

        public static readonly IReadOnlyList<ContentKind> All = new[]
        {
            new ContentKind("weapon", ContentKinds.Weapons, "Waffe", "waffe",
                Several("gun", "weapons_gun", "melee", "weapons_melee"),
                "Stufe (tier) 1 bis 3 heißt: Sie kann als Beute fallen. Mit 0 fällt sie nie.",
                "Zum schnellen Ausprobieren: Trage die Kennung in Content/classes/<klasse>.json ein (guns oder melee).", OwnImage),
            new ContentKind("enemy", ContentKinds.Enemies, "Gegner", "gegner",
                Several("brawler", "enemies_brawler", "shooter", "enemies_shooter"),
                "Trage die Kennung in Content/floors/<nn>.json unter enemyMix ein.",
                "Setze ihn in die Karten dieser Ebene: in Content/levels/e<nn>_v<nn>.json unter spawns bei einer Figur "
                    + "kind ändern.", OwnImage),
            new ContentKind("boss", ContentKinds.Bosses, "Boss", "boss-angriff", One("bosses"),
                "Trage die Kennung in Content/floors/<nn>.json bei boss ein.",
                "In allen Karten dieser Ebene muss eine Figur mit role boss und dieser Kennung (kind) stehen."),
            new ContentKind("class", ContentKinds.Classes, "Klasse", "klasse", One("classes"),
                "order bestimmt den Platz in der Auswahl.",
                "Figur (characters) und Porträts gibt es bisher nur für die vorhandenen Klassen; ohne eigene Bilder nimm deren Kennungen."),
            new ContentKind("mod", ContentKinds.Mods, "Implantat", "mod", One("mods"),
                "Mehr ist nicht nötig: Angebote in der Rast und beim Doc wählen aus allen fertigen Implantaten."),
            new ContentKind("item", ContentKinds.Items, "Item", "item", One("items"),
                "lootWeight und vendingWeight bestimmen, wie oft es fällt oder im Automaten steckt; 0 heißt nie."),
            new ContentKind("affix", ContentKinds.Affixes, "Elite-Implantat", "", One("affixes"),
                "Trage die Kennung in den Karten bei einer Figur unter affixes ein oder in Content/objectives/kill.json "
                    + "bei targetAffixes."),
            new ContentKind("objective", ContentKinds.Objectives, "Auftrag", "auftrag", One("objectives"),
                "Trage die Kennung in Content/floors/<nn>.json unter objectives ein.",
                "Setze ihn in die Karten dieser Ebene: ein Eintrag unter objectives mit type = Kennung, tag und dem "
                    + "Ziel (props oder spawns)."),
            new ContentKind("option", ContentKinds.Options, "Option", "option", One("options"),
                "Eine Option allein bewirkt nichts: Presentation muss sie abfragen, Settings.Value(\"kennung\") oder Choice(\"kennung\")."),
            new ContentKind("prop", ContentKinds.Props, "Möbel", "", One("props"),
                "Setze es in eine Karte: in Content/levels/e<nn>_v<nn>.json unter props ein Eintrag mit kind = Kennung.", OwnImage),
            new ContentKind("floor", ContentKinds.Floors, "Ebene", "level", Array.Empty<ContentTemplate>()),
            new ContentKind("level", ContentKinds.Levels, "Karte", "level", Array.Empty<ContentTemplate>()),
            new ContentKind("tuning", ContentKinds.Tuning, "Stellschrauben", "wert-aendern", Array.Empty<ContentTemplate>())
        };

        /// <summary>Sucht nach dem Namen in Einzahl oder nach dem Ordnernamen; null, wenn es ihn nicht gibt.</summary>
        public static ContentKind Find(string name)
        {
            foreach (ContentKind kind in All)
            {
                if (kind.Name == name || kind.Folder == name)
                {
                    return kind;
                }
            }

            return null;
        }

        /// <summary>Alle Namen für die Hilfe, mit Komma getrennt.</summary>
        public static string Names(bool onlyCreatable)
        {
            var names = new List<string>();
            foreach (ContentKind kind in All)
            {
                if (!onlyCreatable || kind.Templates.Count > 0)
                {
                    names.Add(kind.Name);
                }
            }

            return string.Join(", ", names);
        }

        private static IReadOnlyList<ContentTemplate> One(string file)
        {
            return new[] { new ContentTemplate("", file) };
        }

        private static IReadOnlyList<ContentTemplate> Several(string first, string firstFile, string second, string secondFile)
        {
            return new[] { new ContentTemplate(first, firstFile), new ContentTemplate(second, secondFile) };
        }
    }
}
