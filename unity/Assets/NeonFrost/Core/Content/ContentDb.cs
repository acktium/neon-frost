using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Hält alle geprüften Inhalte des Spiels. Es gibt sie nur fehlerfrei: Wer eine ContentDb hat,
    /// darf sich auf jede Grenze und jeden Verweis verlassen.
    /// </summary>
    public sealed class ContentDb
    {
        internal ContentDb(LoadedContent content)
        {
            Tuning = content.Tuning;
            Weapons = content.Weapons;
            Enemies = content.Enemies;
            Bosses = content.Bosses;
            Classes = content.Classes;
            Mods = content.Mods;
            Items = content.Items;
            Props = content.Props;
            Affixes = content.Affixes;
            Objectives = content.Objectives;
            Options = content.Options;
            Floors = content.Floors;
            Levels = content.Levels;
            Sprites = content.Sprites;
            Sounds = content.Sounds;
            Music = content.Music;
            Texts = content.Texts;
        }

        public TuningSet Tuning { get; }
        public DefTable<WeaponDef> Weapons { get; }
        public DefTable<EnemyDef> Enemies { get; }
        public DefTable<BossDef> Bosses { get; }
        public DefTable<ClassDef> Classes { get; }
        public DefTable<ModDef> Mods { get; }
        public DefTable<ItemDef> Items { get; }
        public DefTable<PropDef> Props { get; }
        public DefTable<AffixDef> Affixes { get; }
        public DefTable<ObjectiveDef> Objectives { get; }
        public DefTable<OptionDef> Options { get; }
        public DefTable<FloorDef> Floors { get; }
        public DefTable<LevelDef> Levels { get; }
        public SpriteCatalogDef Sprites { get; }
        public DefTable<SoundDef> Sounds { get; }
        public MusicDef Music { get; }
        public TextTable Texts { get; }
    }
}
