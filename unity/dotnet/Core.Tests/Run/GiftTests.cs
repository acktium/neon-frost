using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Geschenke, Baum, Rudi und den Obdachlosen: Was herumliegt oder ansprechbar ist, gibt etwas her.</summary>
    public sealed class GiftTests
    {
        // Bewusst nur Kulisse oder Deckung. Wer hier etwas einträgt, sagt damit: Es soll nichts können.
        private static readonly string[] Decoration =
        {
            "bar_counter", "bed", "bench", "chair", "desk", "dumpster", "fire_barrel", "hydrant", "locker", "neon_sign",
            "plant", "server", "shelf", "sofa", "streetlamp", "table"
        };

        [Test]
        public void WalkingOverAGiftOpensItOnceWithoutAnyKey()
        {
            TestWorld world = RunWorlds.Room(3);
            Prop gift = RunWorlds.AddProp(world, "gift", world.Big.Pos + new Vec2(60f, 0f));
            world.Step(5);
            Assert.That(gift.State.IsUsed, Is.False, "Von weitem geht es nicht auf.");
            world.Big.Pos = gift.Pos;
            world.Step(5);
            Assert.That(gift.State.IsUsed && gift.IsDestroyed, Is.True);
            Assert.That(world.CountEvents(SimEventKind.PropUsed), Is.EqualTo(1));
            Assert.That(world.CountEvents(SimEventKind.LootDropped), Is.EqualTo(1));
        }

        [Test]
        public void GiftsHoldCreditsItemsWeaponsAndImplants()
        {
            var seen = new HashSet<string>();
            for (int seed = 1; seed <= 60; seed++)
            {
                TestWorld world = RunWorlds.Room(3);
                for (int i = 0; i < seed; i++)
                {
                    world.Context.Loot.NextFloat();
                }

                RunWorlds.AddProp(world, "gift", world.Big.Pos);
                world.Step(1);
                string item = world.Events.First(e => e.Kind == SimEventKind.LootDropped).Key;
                seen.Add(TestContent.Db.Weapons.Contains(item) ? "weapon" : TestContent.Db.Items.Contains(item) ? "item" : item);
            }

            Assert.That(seen, Is.SupersetOf(new[] { "weapon", "item", PickupKeys.Credits, PickupKeys.Mod }));
        }

        [Test]
        public void TheTreeHealsBothAndGivesEachSomething()
        {
            TestWorld world = RunWorlds.Room(3);
            world.Hit(world.Small, 20f);
            float before = world.Small.Health;
            RunWorlds.AddProp(world, "xmas_tree", world.Big.Pos + new Vec2(40f, 0f));
            RunWorlds.Use(world);
            string[] gifts = world.Events.Where(e => e.Kind == SimEventKind.LootDropped).Select(e => e.Key).ToArray();
            Assert.That(world.Small.Health, Is.GreaterThan(before));
            Assert.That(gifts, Has.Length.EqualTo(3).And.Contain("cookie"));
            Assert.That(gifts.Count(TestContent.Db.Weapons.Contains), Is.EqualTo(1));
        }

        [Test]
        public void RudiJoinsForACookieAndStaysForTheFloor()
        {
            TestWorld world = RunWorlds.Room(3);
            Npc rudi = RunWorlds.AddNpc(world, "reindeer", world.Spot('1'));
            world.Big.Inventory.ItemList.Clear();
            RunWorlds.Use(world);
            Assert.That(rudi.IsAlly, Is.False, "Streicheln allein genügt nicht.");
            Assert.That(world.CountEvents(SimEventKind.Bark), Is.GreaterThan(0));
            world.Big.Inventory.ItemList.Add(new ItemStack("cookie", 1));
            RunWorlds.Use(world);
            Assert.That(world.Big.Inventory.CountOf("cookie"), Is.Zero);
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == "notices.reindeer_joined"), Is.True);
            world.Step(60 * 45);
            Assert.That(rudi.IsAlly, Is.True);
        }

        [Test]
        public void TheHomelessManPrefersACookieAndTakesNothingForNothing()
        {
            TestWorld world = RunWorlds.Room(3);
            Npc man = RunWorlds.AddNpc(world, "hobo", world.Spot('1'));
            world.Context.Run.Credits = 100;
            world.Big.Inventory.ItemList.Clear();
            world.Big.Inventory.ItemList.Add(new ItemStack("cookie", 1));
            RunWorlds.Use(world);
            Assert.That(man.Brain.IsServed, Is.False, "Alle gesund, kein Geheimraum: Er nimmt nichts.");
            world.Hit(world.Small, 20f);
            float before = world.Small.Health;
            RunWorlds.Use(world);
            Assert.That(man.Brain.IsServed, Is.True);
            Assert.That(world.Small.Health, Is.GreaterThan(before));
            Assert.That(world.Big.Inventory.CountOf("cookie"), Is.Zero);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(100));
        }

        [Test]
        public void EveryPropDoesSomethingOrIsDeclaredDecoration()
        {
            var silent = new List<string>();
            foreach (PropDef prop in TestContent.Db.Props.All)
            {
                // Verstecke und Lichtschalter stehen zwar als Interaktion in den Daten, StationDevices bietet sie aber nie an.
                bool isOffered = prop.Interaction != null && prop.Interaction.Kind != PropInteractionKind.Hideout
                    && prop.Interaction.Kind != PropInteractionKind.LightSwitch;
                bool acts = isOffered || prop.Turret != null || prop.Camera != null || prop.Explosion != null
                    || prop.Loot.Count > 0 || prop.Id == TestContent.Db.Tuning.Outbreak.Tank;
                if (!acts)
                {
                    silent.Add(prop.Id);
                }
            }

            Assert.That(silent, Is.EquivalentTo(Decoration),
                "Diese Dinge tun nichts. Gib ihnen eine Wirkung oder trage sie in Decoration ein.");
        }
    }
}
