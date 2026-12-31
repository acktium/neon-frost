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
    /// <summary>Prüft, dass niemand durch einen Boss kommt, seine Antwort auf Rollen, Wiederholungen und Schaden an der Welt.</summary>
    public sealed class BossBodyTests
    {
        [TestCase("krampus", 6)]
        [TestCase("nikolaus", 10)]
        public void RollingIntoABossIsStoppedAndAnsweredWithAnAnnouncedStomp(string kind, int floor)
        {
            var arena = new EnemyArena(floor, isCoop: false);
            Npc boss = arena.Spawn(kind, new Vec2(110f, 0f));
            boss.BossFight.Step = BossStep.Approach;
            boss.BossFight.StepLeft = 5f;
            Vec2 right = Vec2.Right;
            arena.World.Step(1, Inputs.Press(Buttons.Dodge, right));
            Assert.That(arena.World.StepUntil(() => boss.BossFight.LastAttack == "stomp", 1f, Inputs.Walk(right)), Is.True);
            Assert.That(arena.Big.Mode, Is.Not.EqualTo(PlayerMode.Rolling));
            Assert.That(arena.Big.Pos.X, Is.LessThan(boss.Pos.X), "Er kommt nicht hindurch.");
            Assert.That(boss.Brain.Plan.WindupTotal, Is.GreaterThanOrEqualTo(arena.Calm.MinBossAnnounceSeconds));
            Assert.That(arena.World.Events.Count(happened => happened.Key == BossBrain.AnswerNotice), Is.EqualTo(1));
            arena.Fight(4f);
        }

        [Test]
        public void HelpersOfABossNeverCalmDown()
        {
            var arena = new EnemyArena(6);
            Npc boss = arena.Spawn("krampus", new Vec2(260f, 0f));
            HealService.Initialize(boss, boss.MaxHealth * 0.45f, boss.MaxHealth);
            arena.Fight(20f, () => boss.BossFight.SummonsDone > 0);
            arena.World.Step(2);
            Npc[] helpers = arena.Floor.Npcs.Where(npc => npc.Brain.BossId == boss.Id).ToArray();
            Assert.That(helpers, Is.Not.Empty);
            Assert.That(helpers.All(npc => npc.Brain.IsAlerted && npc.Brain.IsProvoked), Is.True);
        }

        [Test]
        public void OnlyMarkedAttacksMayRepeat()
        {
            var arena = new EnemyArena(6, isCoop: false);
            Npc krampus = arena.Spawn("krampus", new Vec2(200f, 0f));
            for (int i = 0; i < krampus.Boss.Phases[0].Attacks.Count; i++)
            {
                string type = krampus.Boss.Phases[0].Attacks[i].TypeName;
                Assert.That(BossChoice.AttackAt(arena.World.Context, krampus, i).MayRepeat, Is.EqualTo(type == "charge" || type == "stomp"),
                    type);
            }
        }

        [TestCase("mortar", true)]
        [TestCase("bomb_carpet", false)]
        public void OnlyTheMortarBreaksTheWorld(string type, bool breaks)
        {
            var arena = new EnemyArena(10, isCoop: false);
            Npc boss = arena.Spawn("nikolaus", new Vec2(260f, 0f));
            boss.BossFight.Phase = 1;
            int place = BossChoice.Find(arena.World.Context, boss, type);
            AttackDirector.TryRequest(arena.World.Context, boss.Id, arena.Big.Id, AttackRightKind.Ranged, 10f);
            BossChoice.AttackAt(arena.World.Context, boss, place).Announce(arena.World.Context, boss, arena.Big);
            Zone mark = arena.Floor.NewZones.Concat(arena.Floor.Zones).First(zone => zone.Effect == ZoneEffect.Blast);
            Assert.That(mark.State.DamagesWorld, Is.EqualTo(breaks));
        }
    }
}
