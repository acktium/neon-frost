using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.Weapons;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft, dass Kacheln, Türtritt, Niederschlag und Flasche ihren Klang melden.</summary>
    public sealed class SoundEventTests
    {
        private static readonly string[] Hall = { "##########", "#A.WDL...#", "##########" };

        [TestCase(3, "glass")]
        [TestCase(4, "wall_break")]
        [TestCase(5, "wall_break")]
        public void BreakingTileNamesItsSound(int x, string sound)
        {
            var world = new TestWorld(Hall);
            TileService.Damage(world.Context, x, 1, 500f, world.Big.Id, isTool: true);
            Assert.That(SoundsOf(world), Is.EqualTo(new[] { sound }));
        }

        // Hält das Schloss den Hieb aus, sagt das ein zweiter Klang.
        [TestCase(4, "door_bash")]
        [TestCase(5, "door_bash door_locked")]
        public void BlowAgainstADoorIsHeard(int x, string sounds)
        {
            var world = new TestWorld(Hall);
            WeaponTiles.HitByMelee(world.Context, x, 1, TestContent.Db.Weapons["bat"], 5f, world.Big.Id);
            Assert.That(SoundsOf(world), Is.EqualTo(sounds.Split(' ')));
        }

        [Test]
        public void TakedownIsHeard()
        {
            var world = new TestWorld("##########", "#.A.u....#", "##########");
            world.Npc.Facing = Math.Vec2.Right;
            world.Npc.Pos = world.Big.Pos + new Math.Vec2(30f, 0f);
            world.Step(1, Inputs.AimAt(world.Npc.Pos, Buttons.Sneak));
            world.Step(1, Inputs.AimAt(world.Npc.Pos, Buttons.Sneak, Buttons.Melee));
            world.Step((int)(world.Context.Tuning.Stealth.TakedownSeconds * Sim.TickRate) + 2, Inputs.AimAt(world.Npc.Pos, Buttons.Sneak));
            Assert.That(world.Npc.Status.IsDisabled, Is.True);
            Assert.That(world.Events.Count(e => e.Kind == SimEventKind.Sound && e.Key == "melee_hit"), Is.EqualTo(1));
        }

        [Test]
        public void ThrownBottleShatters()
        {
            var world = new TestWorld("##########", "#A.......#", "##########");
            world.Step(1, Inputs.AimAt(world.Big.Pos + Math.Vec2.Right * 200f, pressed: Buttons.Distract));
            Assert.That(world.StepUntil(() => world.Events.Any(e => e.Kind == SimEventKind.Sound && e.Key == "glass"), 3f), Is.True);
        }

        private static string[] SoundsOf(TestWorld world)
        {
            return world.Context.Events.Where(e => e.Kind == SimEventKind.Sound).Select(e => e.Key).ToArray();
        }
    }
}
