using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft Deckung hinter Dingen: hohe verbirgt immer, niedrige nur Geduckte, und Schüsse verraten.</summary>
    public sealed class CoverTests
    {
        [Test]
        public void HighCoverHidesAndLowCoverHidesTheSneaking()
        {
            TestWorld high = WorldWith('h');
            Assert.That(PerceptionSystem.CanSee(high.Context, high.Npc, high.Big), Is.False);
            TestWorld low = WorldWith('c');
            Assert.That(PerceptionSystem.CanSee(low.Context, low.Npc, low.Big), Is.True, "stehend sichtbar");
            low.Big.Motion.IsSneaking = true;
            Assert.That(PerceptionSystem.CanSee(low.Context, low.Npc, low.Big), Is.False);
            TestWorld open = WorldWith('.');
            open.Big.Motion.IsSneaking = true;
            Assert.That(PerceptionSystem.CanSee(open.Context, open.Npc, open.Big), Is.True, "Gegenprobe ohne Deckung");
        }

        [Test]
        public void StandingBehindLowCoverIsNoticedLater()
        {
            float open = PerceptionSight.DetectSeconds(WorldWith('.').Context, WorldWith('.').Npc, WorldWith('.').Big);
            TestWorld low = WorldWith('c');
            Assert.That(PerceptionSight.DetectSeconds(low.Context, low.Npc, low.Big),
                Is.EqualTo(open * low.Context.Tuning.Stealth.CoverStandDetectFactor).Within(0.01f));
        }

        [Test]
        public void AShotAndNearnessGiveHimAway()
        {
            TestWorld world = WorldWith('h');
            world.Step(1, Inputs.AimAt(world.Big.Pos - new Vec2(200f, 0f), pressed: Buttons.Fire));
            Assert.That(world.Big.Motion.CoverRevealLeft, Is.GreaterThan(0f));
            Assert.That(PropCover.Hides(world.Context, world.Npc.Pos, world.Big), Is.False);
            world.Big.Motion.CoverRevealLeft = 0f;
            Assert.That(PropCover.Hides(world.Context, world.Npc.Pos, world.Big), Is.True);
            Vec2 near = world.Big.Pos + new Vec2(world.Context.Tuning.Stealth.CoverClosePx - 5f, 0f);
            Assert.That(PropCover.Hides(world.Context, near, world.Big), Is.False);
        }

        private static TestWorld WorldWith(char prop)
        {
            var world = new TestWorld("################", "#..............#", "#...A" + prop + "....s....#", "#..............#",
                "################");
            world.Npc.Facing = -Vec2.Right;
            return world;
        }
    }
}
