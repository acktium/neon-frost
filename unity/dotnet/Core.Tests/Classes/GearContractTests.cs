using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>
    /// Vertrag aller echten Klassen, Items, Implantate und Affixe: programmiert, einsetzbar, Texte ohne offene Platzhalter.
    /// Neue Inhalte sind ohne Änderung an dieser Datei mit geprüft.
    /// </summary>
    public sealed class GearContractTests
    {
        private static readonly string[] Hall =
        {
            "##############", "#............#", "#............#", "#A.B...n.....#", "#............#", "#............#", "##############"
        };

        private static IEnumerable<string> Classes => TestContent.Real.Classes.Ids;
        private static IEnumerable<string> Mods => TestContent.Real.Mods.Ids;
        private static IEnumerable<string> Affixes => TestContent.Real.Affixes.Ids;

        [Test]
        public void NothingIsOnlyPlanned()
        {
            var library = new BlockLibrary(TestContent.Real);
            Assert.That(TestContent.Real.Classes.All.Where(def => library.Ability(def.Id) == null), Is.Empty);
            Assert.That(TestContent.Real.Items.All.Where(def => library.Item(def.Id) == null), Is.Empty);
            Assert.That(TestContent.Real.Mods.All.Where(def => !library.CanOffer(def)), Is.Empty);
            Assert.That(TestContent.Real.Affixes.All.SelectMany(def => def.Passives)
                .Where(spec => library.Passive(spec) == null), Is.Empty);
        }

        [Test]
        public void EveryTextIsFilledIn()
        {
            ContentDb content = TestContent.Real;
            IEnumerable<string> texts = content.Classes.All.SelectMany(def => new[] { def.AbilityDescription, def.PassiveDescription })
                .Concat(content.Items.All.Select(def => def.Description))
                .Concat(content.Mods.All.Select(def => def.Description))
                .Concat(content.Affixes.All.Select(def => def.Description));
            foreach (string text in texts)
            {
                Assert.That(text, Is.Not.Empty);
                Assert.That(Regex.IsMatch(text, @"[{}]|NaN"), Is.False, text);
            }
        }

        [TestCaseSource(nameof(Classes))]
        public void ClassStartsWithItsGearAndAbilityHasACooldown(string classId)
        {
            ClassDef def = TestContent.Real.Classes[classId];
            TestWorld world = GearWorld.Of(classId, Hall);
            Player player = world.Big;
            Assert.That(player.MaxHealth, Is.EqualTo(def.Health));
            Assert.That(player.Weapons.Guns.Select(gun => gun.Def.Id), Is.EqualTo(def.Guns));
            Assert.That(player.Weapons.Melee.Id, Is.EqualTo(def.Melee));
            Assert.That(player.Inventory.Items.Sum(stack => stack.Count), Is.EqualTo(def.Items.Count));
            Assert.That(player.Passives.Slots.Count, Is.EqualTo(def.Passives.Count));
            Assert.That(world.Floor.NotProgrammed.Any(line => line.StartsWith(TestContent.Class + ":")), Is.False);

            world.MakeFight(world.Npc, player);
            world.Hit(player, 5f);
            world.Step(1, GearWorld.Ability(world.Npc.Pos));
            Assert.That(world.CountEvents(SimEventKind.AbilityUsed), Is.EqualTo(1));
            Assert.That(player.Ability.CooldownLeft, Is.EqualTo(def.AbilityCooldownSeconds).Within(0.05f));
            Assert.That(player.Ability.CooldownTotal, Is.EqualTo(def.AbilityCooldownSeconds).Within(0.001f));
        }

        [TestCaseSource(nameof(Mods))]
        public void ModInstallsOnceAndRunsForAWhile(string mod)
        {
            TestWorld world = GearWorld.Of("tank", Hall);
            GearWorld.Install(world, world.Big, mod);
            int slots = world.Big.Passives.Slots.Count;
            GearWorld.Install(world, world.Big, mod);
            Assert.That(world.Big.Passives.Slots.Count, Is.EqualTo(slots));
            Assert.That(world.Big.Mods.Mods.Count(id => id == mod), Is.EqualTo(1));
            world.MakeFight(world.Npc, world.Big);
            world.Step(120, Inputs.AimAt(world.Npc.Pos, Buttons.Fire));
            Assert.That(float.IsNaN(world.Big.Health), Is.False);
        }

        [TestCaseSource(nameof(Mods))]
        public void ModSurvivesTheWayToTheNextFloorWithoutNewGifts(string mod)
        {
            TestWorld world = GearWorld.Of("tank", Hall);
            GearWorld.Install(world, world.Big, mod);
            world.Hit(world.Big, 60f);
            BrotherLoadout loadout = LoadoutService.Store(world.Big);
            Player next = LoadoutService.Restore(world.Context, loadout, world.Big.Pos);
            Assert.That(next.Mods.Has(mod), Is.True);
            Assert.That(next.MaxHealth, Is.EqualTo(world.Big.MaxHealth));
            Assert.That(next.MaxShield, Is.EqualTo(world.Big.MaxShield));
            Assert.That(next.Shield, Is.EqualTo(world.Big.Shield));
            Assert.That(next.Health, Is.LessThan(next.MaxHealth));
        }

        /// <summary>Jeder Wert, den ein Implantat ändert, nennt es im Rechenweg beim Namen.</summary>
        [TestCaseSource(nameof(Mods))]
        public void ExplainNamesTheModForEveryStatItChanges(string mod)
        {
            TestWorld plain = Prepared();
            TestWorld modded = Prepared();
            GearWorld.Install(modded, modded.Big, mod);
            int changed = 0;
            foreach (Stat stat in System.Enum.GetValues(typeof(Stat)))
            {
                float before = PlayerStats.Of(plain.Context, plain.Big, stat, 1f);
                StatSheet sheet = PlayerStats.Fill(modded.Context.Sheet.Start(stat, 1f), modded.Floor, modded.Context.Tuning, modded.Big);
                if (System.MathF.Abs(sheet.Value - before) > 0.0001f)
                {
                    changed++;
                    Assert.That(sheet.Explain(), Does.Contain(TestContent.Real.Mods[mod].Name), stat.ToString());
                }
            }

            bool worksThroughStats = TestContent.Real.Mods[mod].Passives.Any(IsStatBlock);
            Assert.That(changed > 0, Is.EqualTo(worksThroughStats), mod);
        }

        [TestCaseSource(nameof(Affixes))]
        public void AffixRunsOnAnEnemyAndSurvivesItsDeath(string affix)
        {
            var world = new TestWorld("##############", "#A..........1#", "#............#", "##############");
            Npc npc = GearWorld.AddNpc(world, TestContent.Brawler, world.Spot('1'), affix);
            Assert.That(npc.Passives.Slots.Count, Is.EqualTo(TestContent.Real.Affixes[affix].Passives.Count));
            world.MakeFight(npc, world.Big);
            world.Step(240);
            world.Hit(npc, 100000f, SourceSide.Brother, sourceId: world.Big.Id);
            world.Step(5);
            Assert.That(npc.IsStanding, Is.False);
        }

        [Test]
        public void SameGearAndSeedGiveTheSameState()
        {
            Assert.That(PlayedHash(), Is.EqualTo(PlayedHash()));
        }

        private static ulong PlayedHash()
        {
            TestWorld world = GearWorld.Of("santa", Hall);
            GearWorld.Install(world, world.Big, "crit");
            GearWorld.Install(world, world.Small, "drone");
            world.MakeFight(world.Npc, world.Big);
            world.Step(150, GearWorld.Ability(world.Npc.Pos), Inputs.AimAt(world.Npc.Pos, Buttons.Fire));
            return StateHash.OfFloor(world.Floor);
        }

        // Wenig Leben und der Bruder nebenan: So gelten auch Adrenalinpumpe und Bruderherz.
        private static TestWorld Prepared()
        {
            TestWorld world = GearWorld.Of("tank", Hall);
            HealService.Initialize(world.Big, world.Big.MaxHealth * 0.2f, world.Big.MaxHealth);
            return world;
        }

        private static bool IsStatBlock(BlockSpec spec)
        {
            string[] names = { "stat_factor", "crit", "free_shot", "bouncing_bullets", "low_health_rage", "brother_bond", "fast_hacking",
                "ambusher", "silent_steps" };
            return names.Contains(spec.TypeName);
        }
    }
}
