using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft das Schild eines Auftritts und die Meldungen, die sagen, warum jemand angreift oder Alarm gibt.</summary>
    public sealed class EntranceViewTests : HudStage
    {
        [TestCase(6)]
        [TestCase(10)]
        public void ABossIsNamedAndNeverSharesTheScreenWithTheFloorSign(int floor)
        {
            Start("tank", "hacker", floor);
            Paint(Nothing, 0.01f);
            Assert.That(ShowsFloor(), Is.True);
            Npc boss = Floor.Npcs.First(npc => npc.IsBoss);
            Enter(boss, EntranceRole.Boss);
            Paint(Nothing, 0.01f);
            Assert.That(Texts(), Does.Contain(boss.Boss.Name).And.Contain(Text("hud.entrance_boss")));
            Assert.That(ShowsFloor(), Is.False);
            TextTests.Check(_plan.Ui, "Auftritt");
            Floor.Entrance.ActorId = 0;
            Paint(Nothing, 0.01f);
            Assert.That(ShowsFloor(), Is.False, "Das Ebenen-Schild kommt danach nicht wieder.");
        }

        [Test]
        public void EveryPsychoAbilityAndEveryPairOfAffixesFitsTheSign()
        {
            Settle();
            Npc npc = Floor.NpcList.First(other => other.Enemy != null);
            foreach (string ability in TestContent.Real.Tuning.Psycho.Abilities.All.Select(def => def.Id))
            {
                npc.Origin = OriginWith(ability);
                Enter(npc, EntranceRole.Psycho);
                Paint(Nothing, 0.01f);
                Assert.That(Texts().Any(text => text.Contains(TestContent.Real.Tuning.Psycho.Abilities[ability].Name)), Is.True, ability);
                TextTests.Check(_plan.Ui, ability);
            }

            foreach (AffixDef affix in TestContent.Real.Affixes.All)
            {
                npc.AffixList.Clear();
                npc.AffixList.Add(affix.Id);
                npc.AffixList.Add(TestContent.Real.Affixes.All.First().Id);
                Enter(npc, EntranceRole.Elite);
                Paint(Nothing, 0.01f);
                Assert.That(Texts().Any(text => text.Contains(affix.Name)), Is.True, affix.Id);
                TextTests.Check(_plan.Ui, affix.Id);
            }
        }

        [Test]
        public void MessagesWaitUntilTheSignIsGone()
        {
            Settle();
            _hud.Toasts.Clear();
            Enter(Floor.Npcs.First(npc => npc.Enemy != null), EntranceRole.Psycho);
            Paint(new[] { new SimEvent(SimEventKind.AlarmChanged, amount: 1f, key: AlarmReasons.Theft) }, 0.01f);
            Paint(Nothing, 1f);
            Assert.That(Texts(), Does.Not.Contain(Text("notices.alarm_theft")));
            Floor.Entrance.ActorId = 0;
            Paint(Nothing, 0.01f);
            Paint(Nothing, 0.01f);
            Assert.That(_hud.Toasts.Current, Is.EqualTo(Text("notices.alarm_theft")));
        }

        [Test]
        public void AFigureInTheWayMovesTheSignAndANewFloorForgetsIt()
        {
            Settle();
            Npc npc = Floor.Npcs.First(other => other.Enemy != null);
            _plan.View(0).Center = Big.Pos + new Vec2(0f, 2000f);
            Enter(npc, EntranceRole.Psycho);
            Paint(Nothing, 0.01f);
            float free = SignTop();
            Floor.Entrance.ActorId = 0;
            Paint(Nothing, 0.01f);
            _plan.View(0).Center = Big.Pos + new Vec2(0f, 150f);
            Enter(npc, EntranceRole.Psycho);
            Paint(Nothing, 0.01f);
            Assert.That(SignTop(), Is.GreaterThan(free));
            Start("tank", "hacker", 2, keepHud: true);
            Paint(Nothing, 0.01f);
            Assert.That(Texts(), Does.Not.Contain(Text("hud.entrance_psycho")));
        }

        [TestCase(2)]
        [TestCase(8)]
        public void TheReasonOfAnAttackIsSaidOncePerSideAndAgainOnTheNextFloor(int floor)
        {
            Start("tank", "hacker", floor);
            var spotted = new SimEvent(SimEventKind.Spotted, FirstOf(Faction.Gang).Id, Big.Id, key: AttackReasons.Provoked);
            Assert.That(ToastAfter(spotted), Does.Contain(Text("notices.attack_provoked")));
            Assert.That(ToastAfter(spotted), Is.Null);
            Assert.That(ToastAfter(new SimEvent(SimEventKind.Spotted, FirstOf(Faction.Gang).Id, Big.Id)), Is.Null);
            Start("tank", "hacker", floor + 1, keepHud: true);
            spotted = new SimEvent(SimEventKind.Spotted, FirstOf(Faction.Gang).Id, Big.Id, key: AttackReasons.Wanted);
            Assert.That(ToastAfter(spotted), Does.Contain(Text("notices.attack_wanted")));
        }

        [Test]
        public void EveryAlarmSaysItsReason()
        {
            string[] reasons = { AlarmReasons.Trespassing, AlarmReasons.Wanted, AlarmReasons.Theft, AlarmReasons.Hack, AlarmReasons.Noise };
            foreach (string reason in reasons)
            {
                string toast = ToastAfter(new SimEvent(SimEventKind.AlarmChanged, amount: 1f, key: reason));
                Assert.That(toast, Is.EqualTo(Text("notices.alarm_" + reason)));
            }
        }

        private static NpcOrigin OriginWith(string ability)
        {
            string json = "{ \"id\": \"n1\", \"kind\": \"thug\", \"xPx\": 0, \"yPx\": 0, \"faction\": \"psycho\", \"behavior\": \"idle\", "
                + "\"role\": \"psycho\", \"psychoAbility\": \"" + ability + "\" }";
            return new NpcOrigin(new LevelSpawn(ContentFile.Open(new MemoryContentSource().With("spawn.json", json), "spawn.json", "Figur",
                new ContentReadContext())));
        }

        private Npc FirstOf(Faction faction)
        {
            Npc npc = Floor.NpcList.First(other => other.Enemy != null);
            npc.Faction = faction;
            return npc;
        }

        private void Enter(Npc npc, EntranceRole role)
        {
            EntranceState entrance = Floor.Entrance;
            entrance.ActorId = npc.Id;
            entrance.Role = role;
            entrance.Total = 2f;
            entrance.Left = 1f;
        }

        private float SignTop()
        {
            return _plan.Ui.First(item => item.Kind == UiKind.Text && item.Content == Text("hud.entrance_psycho")).Rect.Y;
        }

        private bool ShowsFloor()
        {
            // Unter der Karte darf die Etage weiter stehen; gemeint ist das große Schild.
            return _plan.Ui.Any(item => item.Kind == UiKind.Text && item.Content.Contains(Floor.Def.Name)
                && HudLayout.Banner(true).Contains(item.Rect.Center));
        }

        private static string Text(string key)
        {
            return new UiTexts(TestContent.Real).Get(key);
        }
    }
}
