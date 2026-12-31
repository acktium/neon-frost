using System;
using System.Collections.Generic;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Beschreibt, wo eine Baustein-Familie im Kern liegt.</summary>
    internal sealed class BlockFolder
    {
        public BlockFolder(string key, string germanName, string folder, string baseName, string registry, string suffix = "")
        {
            Key = key;
            GermanName = germanName;
            Folder = folder;
            BaseName = baseName;
            Registry = registry;
            Suffix = suffix;
        }

        /// <summary>Name der Familie im Befehl "new block".</summary>
        public string Key { get; }

        public string GermanName { get; }

        /// <summary>Ordner ab Core, ohne Schrägstrich am Ende.</summary>
        public string Folder { get; }

        public string BaseName { get; }

        /// <summary>Klassenname der Registry; die Datei heißt genauso und liegt im selben Ordner.</summary>
        public string Registry { get; }

        /// <summary>Endung, die alle Klassen der Familie tragen; sie fehlt im Typnamen der JSON-Datei.</summary>
        public string Suffix { get; }

        public string FullFolder => BlockFolders.Core + Folder + "/";
        public string RegistryPath => FullFolder + Registry + ".cs";
    }

    /// <summary>Kennt die acht Baustein-Familien. Eine neue Familie bekommt hier eine Zeile.</summary>
    internal static class BlockFolders
    {
        public const string Core = "Assets/NeonFrost/Core/";

        public static readonly IReadOnlyList<BlockFolder> All = new[]
        {
            new BlockFolder("attack", "Waffenverhalten", "Weapons", "Attack", "AttackRegistry", "Attack"),
            new BlockFolder("hit_effect", "Trefferwirkung", "HitEffects", "HitEffect", "HitEffectRegistry"),
            new BlockFolder("ability", "Fähigkeit", "Abilities", "Ability", "AbilityRegistry"),
            new BlockFolder("item_use", "Item-Wirkung", "Items", "ItemUse", "ItemUseRegistry"),
            new BlockFolder("objective", "Auftragsart", "Objectives", "ObjectiveGoal", "ObjectiveRegistry"),
            new BlockFolder("brain", "Gegnerverhalten", "Brains", "Brain", "BrainRegistry", "Brain"),
            new BlockFolder("boss_attack", "Bossangriff", "Brains/BossAttacks", "BossAttack", "BossAttackRegistry"),
            new BlockFolder("passive", "Dauerwirkung", "Mods", "Passive", "PassiveRegistry")
        };

        /// <summary>Liegt die Datei in einem der Familienordner (Unterordner zählen mit)?</summary>
        public static bool Contains(string path)
        {
            foreach (BlockFolder family in All)
            {
                if (path.StartsWith(family.FullFolder, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
