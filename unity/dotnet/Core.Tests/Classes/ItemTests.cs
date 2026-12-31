using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Items;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Prüft jedes Item: Es wirkt, wird genau einmal verbraucht und bleibt liegen, wenn es nichts brächte.</summary>
    public sealed class ItemTests
    {
        private const string Runner = "runner";

        private static readonly string[] Hall = { "############", "#..........#", "#A.........#", "#..........#", "############" };

        private static IEnumerable<string> Items => TestContent.Real.Items.Ids;

        [TestCaseSource(nameof(Items))]
        public void UsingItTwiceNeverWastesOne(string item)
        {
            TestWorld world = GearWorld.Of(Runner, Hall);
            world.Hit(world.Big, 1f);
            GearWorld.OnlyItem(world.Big, item, 2);
            int used = 0;
            for (int i = 0; i < 2; i++)
            {
                int before = world.Big.Inventory.CountOf(item);
                world.Step(1, GearWorld.UseItem(world.Big.Pos + Vec2.Right * 200f));
                used = before - world.Big.Inventory.CountOf(item) + used;
                Assert.That(world.CountEvents(SimEventKind.ItemUsed), Is.EqualTo(used));
                Assert.That(world.CountEvents(SimEventKind.Refused), Is.EqualTo(i + 1 - used));
            }

            Assert.That(used > 0, Is.EqualTo(item != PickupKeys.Keycard), "Nur die Schlüsselkarte wirkt nie über die Itemtaste.");
        }

        [TestCase("medkit")]
        [TestCase("cookie")]
        public void HealingAtFullHealthIsKept(string item)
        {
            TestWorld world = GearWorld.Of(Runner, Hall);
            GearWorld.OnlyItem(world.Big, item);
            world.Step(1, GearWorld.UseItem(world.Big.Pos + Vec2.Right * 200f));
            Assert.That(world.Big.Inventory.CountOf(item), Is.EqualTo(1));
            Assert.That(world.CountEvents(SimEventKind.Refused), Is.EqualTo(1));
        }

        [Test]
        public void MedkitHealsWhatItSays()
        {
            TestWorld world = GearWorld.Of(Runner, Hall);
            world.Hit(world.Big, 80f);
            float before = world.Big.Health;
            GearWorld.OnlyItem(world.Big, "medkit");
            world.Step(1, GearWorld.UseItem(world.Big.Pos + Vec2.Right * 200f));
            float expected = System.MathF.Min(world.Big.MaxHealth, before + GearWorld.ItemValue("medkit", "health"));
            Assert.That(world.Big.Health, Is.EqualTo(expected).Within(0.01f));
            Assert.That(world.Big.Inventory.Items.Count, Is.EqualTo(0));
        }

        [Test]
        public void MulledWineAndStimRunOut()
        {
            TestWorld world = GearWorld.Of(Runner, Hall);
            float speed = PlayerStats.SpeedOf(world.Context, world.Big);
            GearWorld.OnlyItem(world.Big, "gluehwein");
            world.Step(1, GearWorld.UseItem(world.Big.Pos + Vec2.Right * 200f));
            Assert.That(PlayerStats.Of(world.Context, world.Big, Stat.Damage, 1f),
                Is.EqualTo(GearWorld.ItemValue("gluehwein", "damageFactor")).Within(0.001f));
            GearWorld.OnlyItem(world.Big, "stim");
            world.Step(1, GearWorld.UseItem(world.Big.Pos + Vec2.Right * 200f));
            Assert.That(PlayerStats.SpeedOf(world.Context, world.Big),
                Is.EqualTo(speed * GearWorld.ItemValue("stim", "speedFactor")).Within(0.1f));
            Assert.That(PlayerStats.Of(world.Context, world.Big, Stat.AbilityRecharge, 1f),
                Is.EqualTo(GearWorld.ItemValue("stim", "abilityRechargeFactor")).Within(0.001f));

            float longest = System.MathF.Max(GearWorld.ItemValue("gluehwein", "seconds"), GearWorld.ItemValue("stim", "seconds"));
            world.Step((int)(longest * Sim.TickRate) + 2);
            Assert.That(PlayerStats.Of(world.Context, world.Big, Stat.Damage, 1f), Is.EqualTo(1f));
            Assert.That(PlayerStats.SpeedOf(world.Context, world.Big), Is.EqualTo(speed).Within(0.1f));
            Assert.That(world.Big.Inventory.WineSwayRadians, Is.EqualTo(0f));
        }

        [Test]
        public void GrenadeAndMolotovLandWhereTheyFly()
        {
            TestWorld world = GearWorld.Of(Runner, "############", "#A....u....#", "############");
            GearWorld.OnlyItem(world.Big, "grenade");
            world.Step(80, GearWorld.UseItem(world.Npc.Pos));
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
            Assert.That(world.Npc.Health, Is.LessThan(world.Npc.MaxHealth));

            world = GearWorld.Of(Runner, Hall);
            GearWorld.OnlyItem(world.Big, "molotov");
            world.Step(80, GearWorld.UseItem(world.Big.Pos + Vec2.Right * 200f));
            Assert.That(world.CountEvents(SimEventKind.FireStarted), Is.EqualTo(1));
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Sound && e.Key == "glass"), Is.EqualTo(1));
            Assert.That(world.Floor.ZoneList.Count, Is.EqualTo(1));
        }

        [Test]
        public void EmpHitsRobotsDevicesAndLocksButNoPeople()
        {
            TestWorld world = GearWorld.Of(Runner, "############", "#A.....L...#", "#..........#", "#....u.....#", "############");
            Vec2 center = world.Big.Pos + new Vec2(240f, 48f);
            Npc robot = GearWorld.AddNpc(world, "elfbot", center);
            Prop turret = GearWorld.AddProp(world, "turret", center + new Vec2(-60f, 40f));
            Prop generator = GearWorld.AddProp(world, "generator", center + new Vec2(60f, 40f));
            GearWorld.OnlyItem(world.Big, "emp");
            world.Step(1, GearWorld.UseItem(robot.Pos));
            Assert.That(world.StepUntil(() => world.Big.Ability.Thrown.Count == 0, 3f), Is.True);
            Assert.That(robot.Health, Is.LessThan(robot.MaxHealth));
            Assert.That(robot.Status.Has(StatusKind.Stunned), Is.True);
            Assert.That(turret.State.OffLeft, Is.GreaterThan(0f));
            Assert.That(generator.Health, Is.LessThan(generator.Def.Health));
            Assert.That(world.Floor.DoorList[0].State.IsLocked, Is.False);
            Assert.That(world.Npc.Health, Is.EqualTo(world.Npc.MaxHealth));
        }

        [Test]
        public void GrenadeStillExplodesWhenTheThrowerGoesDown()
        {
            TestWorld world = GearWorld.Of(Runner, Hall);
            GearWorld.OnlyItem(world.Big, "grenade");
            world.Step(1, GearWorld.UseItem(world.Big.Pos + Vec2.Right * 300f));
            PlayerModes.Enter(world.Big, PlayerMode.Downed, 0f);
            world.Step(120);
            Assert.That(world.CountEvents(SimEventKind.Explosion), Is.EqualTo(1));
        }

        [Test]
        public void SelectionWrapsAndSurvivesAnEmptyStack()
        {
            TestWorld world = GearWorld.Of(Runner, Hall);
            GearWorld.OnlyItem(world.Big, "medkit");
            Pockets.Give(world.Big, "grenade");
            Pockets.Give(world.Big, "stim");
            world.Step(1, Inputs.Press(Buttons.PrevItem));
            Assert.That(world.Big.Inventory.Current.Item, Is.EqualTo("stim"));
            world.Step(1, Inputs.Press(Buttons.NextItem));
            Assert.That(world.Big.Inventory.Current.Item, Is.EqualTo("medkit"));
            Pockets.Select(world.Big, 1);
            Assert.That(Pockets.TryTake(world.Big, "medkit"), Is.True);
            Assert.That(world.Big.Inventory.Current.Item, Is.EqualTo("grenade"));
            Assert.That(Pockets.TryTake(world.Big, PickupKeys.Keycard), Is.False);
        }

        [Test]
        public void EveryRefusalHasAText()
        {
            foreach (System.Reflection.FieldInfo field in typeof(NeonFrost.Core.Abilities.RefusalKeys).GetFields())
            {
                Assert.That(TestContent.Real.Texts.Keys.Contains((string)field.GetValue(null)), Is.True, field.Name);
            }
        }
    }
}
