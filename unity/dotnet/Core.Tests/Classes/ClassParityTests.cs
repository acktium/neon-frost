using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Prüft die Versprechen der Klassentexte, die Heilung durch Töten, den Sprunghieb und das EMP an der Vorlage.</summary>
    public sealed class ClassParityTests
    {
        private const string Hacker = "hacker";
        private static readonly string[] Hall = { "############", "#..........#", "#A......B..#", "#..........#", "############" };

        [TestCase(false)]
        [TestCase(true)]
        public void PyroTakesHalfFromExplosionsWhateverArmorHeWears(bool isArmored)
        {
            TestWorld plain = GearWorld.Of("runner", Hall);
            TestWorld pyro = GearWorld.Of("pyro", Hall);
            foreach (TestWorld world in new[] { plain, pyro })
            {
                if (isArmored)
                {
                    GearWorld.Install(world, world.Big, "armor");
                }
            }

            float full = plain.Hit(plain.Big, 40f, flags: HitFlags.Explosion).HealthLost;
            float half = pyro.Hit(pyro.Big, 40f, flags: HitFlags.Explosion).HealthLost;
            Assert.That(half, Is.EqualTo(full * 0.5f).Within(0.01f));
            Assert.That(pyro.Context.Content.Classes[TestContent.Class].PassiveDescription, Does.Contain("50 %"));
        }

        [Test]
        public void HackedRobotBurnsOutWithoutLootKillOrAlarm()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Npc robot = GearWorld.AddNpc(world, "elfbot", world.Big.Pos + Vec2.Right * 100f);
            Npc friend = GearWorld.AddNpc(world, "elfbot", world.Big.Pos + new Vec2(140f, 48f));
            world.Step(1, GearWorld.Ability(robot.Pos));
            Assert.That(robot.IsAlly, Is.True);
            friend.Status.Set(StatusKind.Stunned, 100f);
            robot.AllyLeft = 0.05f;
            int kills = world.Context.Run.Statistics.Kills;
            world.Step(6);
            Assert.That(world.Floor.NpcList.Contains(robot), Is.False);
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Death && e.TargetId == robot.Id && e.SourceId == 0), Is.True);
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == "notices.robot_burnt_out"), Is.True);
            Assert.That(world.Floor.PickupList, Is.Empty);
            Assert.That(world.Context.Run.Statistics.Kills, Is.EqualTo(kills));
            Assert.That(friend.Brain.IsAlerted, Is.False);
        }

        [Test]
        public void HackerSensesNearEnemiesThroughWallsOnly()
        {
            var rows = new[] { "############", "#A..#..n...#", "#...#......#", "#...#......#", "############" };
            CheckSense(GearWorld.Of(Hacker, rows), true);
            CheckSense(GearWorld.Of("runner", rows), false);
            CheckSense(GearWorld.Of(Hacker, "############", "#A.....n...#", "############"), false);
        }

        private static void CheckSense(TestWorld world, bool isSensed)
        {
            Assert.That(EnemySight.SensesThroughWall(world.Context, world.Big, world.Npc), Is.EqualTo(isSensed));
            world.Npc.AllyLeft = 10f;
            Assert.That(EnemySight.SensesThroughWall(world.Context, world.Big, world.Npc), Is.False, "Freunde nie.");
        }

        [Test]
        public void SenseEndsAtItsRectangle()
        {
            TestWorld world = GearWorld.Of(Hacker, "######################", "#A..#................#", "######################");
            Vec2 half = world.Big.Passives.SenseHalfSizePx;
            Npc near = GearWorld.AddNpc(world, TestContent.Brawler, world.Big.Pos + Vec2.Right * (half.X - 5f));
            Npc far = GearWorld.AddNpc(world, TestContent.Brawler, world.Big.Pos + Vec2.Right * (half.X + 5f));
            Assert.That(EnemySight.SensesThroughWall(world.Context, world.Big, near), Is.True);
            Assert.That(EnemySight.SensesThroughWall(world.Context, world.Big, far), Is.False);
        }

        [Test]
        public void BloodFilterAndCandyCaneHealTogetherOncePerPause()
        {
            var world = new TestWorld("############", "#A.n.u.....#", "############");
            GearWorld.Install(world, world.Big, "vamp");
            world.Big.Health = 20f;
            foreach (Npc npc in world.Floor.NpcList)
            {
                KillWithCane(world, npc);
            }

            Assert.That(world.Big.Health, Is.EqualTo(29f).Within(0.01f), "5 aus dem Blutfilter und 4 aus der Zuckerstange, einmal.");
            Assert.That(world.Big.Weapons.KillHealLeft, Is.EqualTo(2f));
        }

        private static void KillWithCane(TestWorld world, Npc npc)
        {
            DamageService.Apply(world.Context, npc, new HitRequest
            {
                SourceId = world.Big.Id, Side = SourceSide.Brother, Damage = 10000f, Type = DamageType.Blunt, Flags = HitFlags.Melee,
                Pos = npc.Pos, Weapon = TestContent.Db.Weapons["candycane"]
            });
        }

        [Test]
        public void BrotherStaysInControlDuringTheLeap()
        {
            var world = new TestWorld("################", "#..............#", "#.....A........#", "#..............#", "################");
            Vec2 ahead = world.Big.Pos + Vec2.Right * 200f;
            world.Step(1, Inputs.AimAt(ahead, pressed: Buttons.Dodge, move: Vec2.Right));
            world.Step(5, Inputs.AimAt(ahead));
            world.Step(1, Inputs.AimAt(ahead, pressed: Buttons.Melee));
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Leaping));
            float height = world.Big.Pos.Y;
            world.Step(4, Inputs.AimAt(ahead, pressed: Buttons.Fire, move: Vec2.Down));
            Assert.That(world.Big.Pos.Y, Is.GreaterThan(height + 2f), "Er läuft schon wieder.");
            Assert.That(world.CountEvents(SimEventKind.Shot), Is.GreaterThan(0));
        }

        [TestCase("streetlamp")]
        [TestCase("neon_sign")]
        [TestCase("generator")]
        [TestCase("camera")]
        public void EmpDarkensLampsForAWhile(string kind)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop near = GearWorld.AddProp(world, kind, world.Big.Pos + new Vec2(200f, -40f));
            var emp = (Abilities.IThrownEffect)world.Context.Blocks.Item("emp");
            emp.Land(world.Context, world.Big, world.Big.Pos);
            float seconds = GearWorld.ItemValue("emp", "deviceOffSeconds");
            Assert.That(near.State.OffLeft, Is.EqualTo(seconds));
            near.State.OffLeft = 0.05f;
            world.Step(6);
            Assert.That(near.State.OffLeft, Is.EqualTo(0f), "Es geht von selbst wieder an.");
        }
    }
}
