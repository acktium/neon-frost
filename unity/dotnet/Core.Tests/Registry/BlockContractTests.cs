using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Brains.BossAttacks;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.HitEffects;
using NeonFrost.Core.Items;
using NeonFrost.Core.Mods;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.Weapons;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Registry
{
    /// <summary>Prüft den Vertrag aller Bausteine: eingetragen, unveränderlich, nicht zugleich als geplant geführt.</summary>
    public sealed class BlockContractTests
    {
        private static readonly IReadOnlyDictionary<BlockFamily, Type> Bases = new Dictionary<BlockFamily, Type>
        {
            { BlockFamily.Attack, typeof(Attack) },
            { BlockFamily.HitEffect, typeof(HitEffect) },
            { BlockFamily.Ability, typeof(Ability) },
            { BlockFamily.ItemUse, typeof(ItemUse) },
            { BlockFamily.Objective, typeof(ObjectiveGoal) },
            { BlockFamily.Brain, typeof(Brain) },
            { BlockFamily.BossAttack, typeof(BossAttack) },
            { BlockFamily.Passive, typeof(Passive) }
        };

        private static BlockFamily[] Families => (BlockFamily[])Enum.GetValues(typeof(BlockFamily));

        [TestCaseSource(nameof(Families))]
        public void EveryBlockClassIsRegistered(BlockFamily family)
        {
            IReadOnlyList<Type> registered = new GameBlocks().RegistryOf(family).BlockTypes;
            foreach (Type type in ClassesOf(family))
            {
                Assert.That(registered.Contains(type), Is.True, "Der Baustein " + type.Name + " ist nicht eingetragen. Ergänze in "
                    + Bases[family].Namespace + " in der Registry: .Register(\"name_in_json\", r => new " + type.Name + "(r))");
            }
        }

        [TestCaseSource(nameof(Families))]
        public void ProgrammedBlocksAreNoLongerListedAsPlanned(BlockFamily family)
        {
            string[] both = new GameBlocks().RegistryOf(family).TypeNames.Intersect(new PlannedBlocks().TypeNames(family)).ToArray();
            Assert.That(both, Is.Empty, "Streiche diese Bausteine aus der Liste Planned… in Defs/Blocks.");
        }

        [TestCaseSource(nameof(Families))]
        public void BlocksAreSealedAndNeverChange(BlockFamily family)
        {
            foreach (Type type in ClassesOf(family))
            {
                Assert.That(type.IsSealed, Is.True, type.Name + " muss sealed sein.");
                System.Reflection.FieldInfo[] changeable = type
                    .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(field => !field.IsInitOnly).ToArray();
                Assert.That(changeable, Is.Empty, type.Name + " merkt sich etwas; laufender Zustand gehört ins Model.");
            }
        }

        [Test]
        public void EveryRealContentBuildsItsProgrammedBlocks()
        {
            var library = new BlockLibrary(TestContent.Real);
            Assert.That(library.Weapon("pistol").IsProgrammed, Is.True);
            foreach (WeaponDef weapon in TestContent.Real.Weapons.All)
            {
                Assert.That(library.CanAppear(TestContent.Real, weapon.Id), Is.EqualTo(library.Weapon(weapon.Id).IsProgrammed));
            }
        }

        [Test]
        public void MissingBlocksAreNamedOncePerFamily()
        {
            IReadOnlyList<string> lines = ProgrammedReport.Missing();
            Assert.That(lines.Count, Is.LessThanOrEqualTo(Families.Length));
            foreach (string line in lines)
            {
                Assert.That(line, Does.StartWith("Noch nicht programmiert, "));
            }
        }

        [Test]
        public void UnknownFieldInAProgrammedBlockIsReported()
        {
            MemoryContentSource source = TestContent.CreateSource();
            string path = "weapons/" + TestContent.Gun + ".json";
            source.With(path, source.ReadText(path).Replace("\"rangePx\"", "\"rangePxx\""));
            ContentLoadResult result = ContentLoader.Load(source);
            Assert.That(result.IsLoaded, Is.False);
            Assert.That(result.Problems.Format(), Does.Contain("rangePx").And.Contain(path));
        }

        private static IEnumerable<Type> ClassesOf(BlockFamily family)
        {
            return typeof(GameBlocks).Assembly.GetTypes().Where(type => !type.IsAbstract && Bases[family].IsAssignableFrom(type));
        }
    }
}
