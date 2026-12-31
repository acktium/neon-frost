using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Core.Content
{
    /// <summary>Hält während des Ladens alle gelesenen Inhalte samt ihren Dateien, noch ungeprüft.</summary>
    internal sealed class LoadedContent
    {
        private readonly Dictionary<string, FieldReader> files = new Dictionary<string, FieldReader>(StringComparer.Ordinal);

        public TuningSet Tuning { get; set; }
        public DefTable<WeaponDef> Weapons { get; set; }
        public DefTable<EnemyDef> Enemies { get; set; }
        public DefTable<BossDef> Bosses { get; set; }
        public DefTable<ClassDef> Classes { get; set; }
        public DefTable<ModDef> Mods { get; set; }
        public DefTable<ItemDef> Items { get; set; }
        public DefTable<PropDef> Props { get; set; }
        public DefTable<AffixDef> Affixes { get; set; }
        public DefTable<ObjectiveDef> Objectives { get; set; }
        public DefTable<OptionDef> Options { get; set; }
        public DefTable<FloorDef> Floors { get; set; }
        public DefTable<LevelDef> Levels { get; set; }
        public SpriteCatalogDef Sprites { get; set; }
        public DefTable<SoundDef> Sounds { get; set; }
        public MusicDef Music { get; set; }
        public TextTable Texts { get; set; }

        public IReadOnlyDictionary<string, FieldReader> Files => files;

        public void AddFile(string kind, string id, FieldReader reader)
        {
            files[kind + "/" + id] = reader;
        }

        public FieldReader FileOf(string kind, string id)
        {
            return files[kind + "/" + id];
        }
    }
}
