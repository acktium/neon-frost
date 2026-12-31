using System;
using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Content.Rules;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Liest alle Inhaltsdateien in fester Reihenfolge: erst tuning (seine Zahlen füllen Platzhalter), dann alles Übrige
    /// (Texte nach den Gegnern, weil sie auch deren Zahlen nennen),
    /// dann Verweise, zuletzt Fachregeln. Sammelt Fehler, statt beim ersten aufzuhören.
    /// </summary>
    internal sealed class ContentFiles
    {
        private const string Extension = ".json";
        private const string SpriteFile = "sprites/sprites.json";
        private const string SoundFile = "sounds/sounds.json";
        private const string MusicFile = "music/music.json";

        private readonly IContentSource source;
        private readonly ContentReadContext context;
        private readonly BlockReader blocks;
        private readonly LoadedContent content = new LoadedContent();
        private readonly KnownKeys keys = new KnownKeys();
        private readonly Dictionary<string, object> tuningNumbers = new Dictionary<string, object>(StringComparer.Ordinal);
        private readonly HashSet<string> openedPaths = new HashSet<string>(StringComparer.Ordinal);

        public ContentFiles(IContentSource source, IBlockCatalog catalog, ContentReadContext context)
        {
            this.source = source;
            this.context = context;
            blocks = new BlockReader(catalog);
        }

        public LoadedContent ReadAll()
        {
            ReadTuning();
            ReadAssets();
            content.Weapons = ReadFolder(ContentKinds.Weapons, r => new WeaponDef(r));
            content.Enemies = ReadFolder(ContentKinds.Enemies, r => new EnemyDef(r));
            content.Props = ReadFolder(ContentKinds.Props, r => new PropDef(r));
            content.Bosses = ReadFolder(ContentKinds.Bosses, r => new BossDef(r));
            content.Classes = ReadFolder(ContentKinds.Classes, r => new ClassDef(r));
            ReadTexts();
            content.Mods = ReadFolder(ContentKinds.Mods, r => new ModDef(r));
            content.Items = ReadFolder(ContentKinds.Items, r => new ItemDef(r));
            content.Affixes = ReadFolder(ContentKinds.Affixes, r => new AffixDef(r));
            content.Objectives = ReadFolder(ContentKinds.Objectives, r => new ObjectiveDef(r));
            content.Options = ReadFolder(ContentKinds.Options, r => new OptionDef(r));
            content.Floors = ReadFolder(ContentKinds.Floors, r => new FloorDef(r));
            content.Levels = ReadFolder(ContentKinds.Levels, r => new LevelDef(r));
            ReportUnreadFiles();
            keys.CheckReferences(context);
            new ContentRules(content, source, context.Problems).CheckAll();
            return content;
        }

        private void ReadTuning()
        {
            var readers = new List<FieldReader>();
            content.Tuning = new TuningSet(theme =>
            {
                FieldReader reader = Open(PathOf(ContentKinds.Tuning, theme), ContentKinds.Tuning + "/" + theme);
                if (reader != null)
                {
                    Placeholders.Collect(reader.Source, theme + ".", tuningNumbers);
                    content.AddFile(ContentKinds.Tuning, theme, reader);
                    readers.Add(reader);
                }

                return reader;
            });
            readers.ForEach(reader => reader.Finish());
            keys.Set(ContentKinds.Tiles, content.Tuning.Tiles?.Kinds.Ids);
            keys.Set(ContentKinds.PsychoAbilities, content.Tuning.Psycho?.Abilities.Ids);
        }

        private void ReadAssets()
        {
            FieldReader sprites = Open(SpriteFile, ContentKinds.Sprites);
            if (sprites != null)
            {
                content.Sprites = new SpriteCatalogDef(sprites);
                sprites.Finish();
                keys.Set(ContentKinds.Sprites, ConvertAll(content.Sprites.Sprites, sprite => sprite.Id));
                keys.Set(ContentKinds.Characters, ConvertAll(content.Sprites.Characters, character => character.Id));
            }

            FieldReader sounds = Open(SoundFile, ContentKinds.Sounds);
            if (sounds != null)
            {
                var defs = new List<SoundDef>();
                foreach (KeyValuePair<string, FieldReader> entry in sounds.ObjectMap("sounds", 1, 1000, "Klänge nach Kennung"))
                {
                    defs.Add(new SoundDef(entry.Key, entry.Value));
                }

                sounds.Finish();
                content.Sounds = new DefTable<SoundDef>(ContentKinds.Sounds, defs);
                keys.Set(ContentKinds.Sounds, content.Sounds.Ids);
            }

            FieldReader music = Open(MusicFile, ContentKinds.Music);
            if (music != null)
            {
                content.Music = new MusicDef(music);
                music.Finish();
                keys.Set(ContentKinds.Music, content.Music.Tracks.Ids);
            }
        }

        private void ReadTexts()
        {
            var texts = new TextTable();
            foreach (string path in source.ListFiles(ContentKinds.Texts, Extension))
            {
                FieldReader reader = Open(path, ContentKinds.Texts);
                if (reader != null)
                {
                    texts.Read(reader, IdOf(path), tuningNumbers);
                    reader.Finish();
                }
            }

            content.Texts = texts;
            keys.Set(ContentKinds.Texts, texts.Keys);
        }

        private DefTable<T> ReadFolder<T>(string kind, Func<DefReader, T> create) where T : Def
        {
            var defs = new List<T>();
            var ids = new List<string>();
            foreach (string path in source.ListFiles(kind, Extension))
            {
                string id = IdOf(path);
                if (ids.Contains(id))
                {
                    context.Problems.Add(ProblemFactory.BrokenRule(path, 1, "", "Kennung doppelt vergeben", "\"" + id + "\"",
                        "jeder Dateiname einmal unter " + kind, ProblemFactory.DefaultConsequence, "Benenne eine der Dateien um."));
                    openedPaths.Add(path);
                    continue;
                }

                // Die Kennung gilt auch, wenn die Datei kaputt ist: Sonst meldete jeder Verweis auf sie einen Folgefehler.
                ids.Add(id);
                FieldReader reader = Open(path, kind);
                if (reader != null)
                {
                    defs.Add(create(new DefReader(reader, id, blocks, tuningNumbers)));
                    reader.Finish();
                    content.AddFile(kind, id, reader);
                    if (kind == ContentKinds.Enemies || kind == ContentKinds.Props || kind == ContentKinds.Classes)
                    {
                        Placeholders.Collect(reader.Source, kind + "." + id + ".", tuningNumbers);
                    }
                }
            }

            keys.Set(kind, ids);
            return new DefTable<T>(kind, defs);
        }

        private FieldReader Open(string path, string contentKind)
        {
            openedPaths.Add(path);
            return ContentFile.Open(source, path, contentKind, context);
        }

        // Eine Datei im falschen Ordner fiele sonst nie auf: Sie hätte einfach keine Wirkung.
        private void ReportUnreadFiles()
        {
            foreach (string path in source.ListFiles("", Extension))
            {
                if (!openedPaths.Contains(path))
                {
                    context.Problems.Add(ProblemFactory.BrokenRule(path, 1, "", "Datei wird nirgends gelesen", path,
                        "ein Ordner oder Name, den der Lader kennt", "Der Inhalt hätte keine Wirkung.",
                        "Verschiebe oder lösche die Datei; Vorlagen beginnen mit einem Unterstrich."));
                }
            }
        }

        private static string PathOf(string folder, string id)
        {
            return folder + "/" + id + Extension;
        }

        private static string IdOf(string path)
        {
            return Path.GetFileNameWithoutExtension(path);
        }

        private static IReadOnlyList<string> ConvertAll<T>(IReadOnlyList<T> items, Func<T, string> convert)
        {
            var result = new List<string>(items.Count);
            foreach (T item in items)
            {
                result.Add(convert(item));
            }

            return result;
        }
    }
}
