using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Prüft, dass ein Boss und seine Helfer zusammenhalten und dass nur eine Rolle in ihn hinein Antwort bekommt.</summary>
    public sealed class BossHelperTests
    {
        [TestCase("krampus", 6)]
        [TestCase("nikolaus", 10)]
        public void NobodyOnTheSideOfTheBossFightsAnother(string kind, int floor)
        {
            var arena = new EnemyArena(floor);
            FloorContext c = arena.World.Context;
            Npc boss = arena.Spawn(kind, new Vec2(260f, 0f));
            HealService.Initialize(boss, boss.MaxHealth * 0.2f, boss.MaxHealth);
            arena.Fight(40f, () => boss.BossFight.SummonsDone == boss.Boss.Summons.Count);
            arena.World.Step(2);
            Npc[] side = arena.Floor.Npcs.Where(npc => npc == boss || npc.Brain.BossId == boss.Id).ToArray();
            Assert.That(side.Length, Is.GreaterThan(1));
            foreach (Npc a in side)
            {
                Assert.That(side.Where(b => FactionRules.IsHostileTo(c, a, b)).Select(b => a.Kind + " gegen " + b.Kind), Is.Empty);
                Assert.That(a == boss || FactionRules.IsHostileToBrothers(c, a), Is.True);
            }
        }

        [TestCase(PlayerMode.Rolling, true)]
        [TestCase(PlayerMode.Leaping, false)]
        public void OnlyARollIntoHimIsAnswered(PlayerMode mode, bool isAnswered)
        {
            var arena = new EnemyArena(6, isCoop: false);
            Npc boss = arena.Spawn("krampus", new Vec2(260f, 0f));
            boss.BossFight.Step = BossStep.Approach;
            boss.BossFight.IsAnswerDue = false;
            MotionService.Teleport(arena.Big, boss.Pos - new Vec2(boss.Radius, 0f));
            PlayerModes.Enter(arena.Big, mode, 0.3f);
            Brains.BossBody.Block(arena.World.Context, boss);
            Assert.That(boss.BossFight.IsAnswerDue, Is.EqualTo(isAnswered));
            Assert.That(Vec2.Distance(arena.Big.Pos, boss.Pos), Is.GreaterThan(boss.Radius), "Hinaus muss er immer.");
        }
    }
}
