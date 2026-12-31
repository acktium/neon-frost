using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, dass niemand durch eine Wand hindurch etwas bedient und trotzdem auf jeder Karte alles bedienbar bleibt.</summary>
    [Parallelizable(ParallelScope.All)]
    public sealed class ArmsReachTests
    {
        private static IEnumerable<string> LevelIds => TestContent.Real.Levels.All.Select(level => level.Id);

        [TestCase("e01_v05", 1708f, 340f)]
        [TestCase("e08_v04", 2050f, 496f)]
        [TestCase("e09_v01", 334f, 2002f)]
        public void AnObjectiveBehindAWallIsNoTarget(string level, float x, float y)
        {
            FloorContext c = RealFloor.Of(TestContent.Real.Levels[level]);
            Player big = c.Floor.PlayerOf(BrotherId.Big);
            MotionService.Teleport(big, new Vec2(x, y));
            Prop[] near = c.Floor.Props.Where(prop => ObjectiveTargets.IsOpen(c.Floor, prop.Id)
                && Vec2.Distance(PropInteraction.EdgeOf(prop, big), big.Pos) <= c.Tuning.Interaction.ObjectiveRangePx).ToArray();
            Assert.That(near, Is.Not.Empty, "Das Auftragsding steht nah genug, nur eben hinter der Wand.");
            bool hasTarget = InteractionList.TryFind(c, big, out InteractionTarget target);
            Assert.That(hasTarget && near.Any(prop => prop.Id == target.Id), Is.False);
        }

        [TestCaseSource(nameof(LevelIds))]
        public void EveryThingThatWasInReachStaysUsable(string level)
        {
            FloorContext c = RealFloor.Of(TestContent.Real.Levels[level]);
            Player big = c.Floor.PlayerOf(BrotherId.Big);
            var reach = new ReachMap(c.Floor, LevelChecker.CheckRadiusPx, canOpenLocked: true);
            Assert.That(reach.FloodFrom(big.Pos), Is.True);
            foreach (Prop prop in c.Floor.Props)
            {
                bool isObjective = ObjectiveTargets.IsOpen(c.Floor, prop.Id);
                float range = isObjective ? c.Tuning.Interaction.ObjectiveRangePx : c.Tuning.Interaction.PropRangePx;
                Vec2[] places = PlacesAround(c, reach, big, prop, range).ToArray();
                bool hasUse = places.Any(place => IsUsable(c, big, prop, place));
                Assert.That(!hasUse && isObjective && prop.Def.Interaction != null, Is.False, prop.Def.Id + ": Auftrag unerreichbar");
                bool isInReach = places.Any(place => IsUsable(c, big, prop, place) && PropInteraction.IsInArmsReach(c.Floor, prop, big));
                Assert.That(hasUse && !isInReach, Is.False, prop.Def.Id + " bei " + prop.Pos.X + "/" + prop.Pos.Y);
            }
        }

        private static IEnumerable<Vec2> PlacesAround(FloorContext c, ReachMap reach, Player player, Prop prop, float range)
        {
            RectF body = prop.Def.Body == null ? new RectF(prop.Pos.X, prop.Pos.Y, 0f, 0f) : prop.Body;
            for (float y = body.Top - range; y <= body.Bottom + range; y += ReachMap.StepPx)
            {
                for (float x = body.Left - range; x <= body.Right + range; x += ReachMap.StepPx)
                {
                    var place = new Vec2(x, y);
                    if (reach.Contains(place) && Vec2.Distance(body.ClosestPoint(place), place) <= range)
                    {
                        yield return place;
                    }
                }
            }
        }

        private static bool IsUsable(FloorContext c, Player player, Prop prop, Vec2 place)
        {
            MotionService.Teleport(player, place);
            return prop.Def.Interaction != null
                && (HideoutService.IsHideout(prop) || Devices.IsLamp(prop) || StationDevices.TryOffer(c, player, prop, out _));
        }
    }
}
