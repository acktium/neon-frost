using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft, dass Balken, Kästen und Schilder erklären, was geschieht: Trefferrichtung, Aufzug, Dienste, Boss.</summary>
    public sealed class HudExplainTests : HudStage
    {
        [Test]
        public void ChargeAndHeatAreSharesOfTheWeapon()
        {
            Big.Weapons.GunList[0] = new WeaponSlot(TestContent.Real.Weapons["railgun"]);
            Big.Weapons.ActiveGun = 0;
            Big.Weapons.Charge = 0.3f;
            float full = 0.3f / HudPreview.ChargeFraction(_session, Big);
            Assert.That(full, Is.GreaterThan(0.31f));
            Big.Weapons.Charge = full * 0.5f;
            Assert.That(HudPreview.ChargeFraction(_session, Big), Is.EqualTo(0.5f).Within(0.01f));
            Big.Weapons.Charge = 0f;
            Big.Weapons.Melee = TestContent.Real.Weapons["chainsaw"];
            Big.Weapons.HeatLock = 0.5f;
            float lockShare = HudPreview.HeatLockFraction(_session, Big);
            Assert.That(lockShare, Is.GreaterThan(0f).And.LessThan(1f), "Die Sperre läuft sichtbar ab.");
            Big.Weapons.HeatLock = 0f;
            Big.Weapons.Heat = 0.5f;
            Assert.That(HudPreview.HeatFraction(_session, Big), Is.GreaterThan(0f).And.LessThan(1f));
        }

        [Test]
        public void ReloadBarStandsOverTheBrotherButNotOverADownedOne()
        {
            Big.Weapons.Active.ReloadTotal = 2f;
            Big.Weapons.Active.ReloadLeft = 1f;
            Settle();
            Assert.That(BarsAbove(Big), Is.EqualTo(1));
            Big.Mode = PlayerMode.Downed;
            Settle();
            Assert.That(BarsAbove(Big), Is.EqualTo(0));
        }

        [Test]
        public void HitsShowTheirDirectionAndMergeWhenTheyComeFromTheSameSide()
        {
            var hits = new HurtDirections(TestContent.Real.Tuning.Feedback, AllSprites());
            hits.Add(Big, new Vec2(1f, 0f), 5f);
            hits.Add(Big, new Vec2(1f, -0.1f), 60f);
            Assert.That(hits.CountOf(BrotherId.Big), Is.EqualTo(1));
            Assert.That(hits.StrongestOf(BrotherId.Big).Angle, Is.EqualTo(0f).Within(0.2f));
            Assert.That(hits.StrongestOf(BrotherId.Big).Strength, Is.EqualTo(1f).Within(0.01f));
            hits.Add(Big, new Vec2(1f, 0f), 5f);
            Assert.That(hits.StrongestOf(BrotherId.Big).Strength, Is.EqualTo(1f).Within(0.01f), "Ein leichter Treffer schwächt nichts ab.");
            hits.Add(Big, new Vec2(0f, -1f), 5f);
            Assert.That(hits.CountOf(BrotherId.Big), Is.EqualTo(2));
            hits.Update(Floor, TestContent.Real.Tuning.Feedback.DirectionSeconds + 0.1f);
            Assert.That(hits.CountOf(BrotherId.Big), Is.Zero);
        }

        [Test]
        public void HackTargetShowsCostAndMemory()
        {
            Npc target = Floor.Npcs[0];
            target.Pos = Big.Pos + new Vec2(180f, 0f);
            Small.Ability.HackTargetId = target.Id;
            Small.Ability.HackPos = target.Pos;
            Small.Ability.HackCost = 4f;
            Small.Ability.Memory = 2f;
            Settle();
            UiItem cost = _plan.Ui.Single(item => item.Kind == UiKind.Text && item.Content == "Kosten 4, Speicher 2");
            Assert.That(cost.Color.R, Is.EqualTo(HudStyle.Danger.R));
            TextTests.Check(_plan.Ui, "Fernhack");
        }

        [Test]
        public void HackLabelSaysWhatTheChosenHackDoesAndWhenItIsReady()
        {
            Npc target = Floor.Npcs[0];
            target.Pos = Big.Pos + new Vec2(180f, 0f);
            Small.Ability.HackTargetId = target.Id;
            Small.Ability.HackPos = target.Pos;
            Small.Ability.HackCost = 2f;
            Small.Ability.Memory = 9f;
            Small.Ability.MemoryMax = 10f;
            Small.Ability.HackKind = HackTargetKind.Robot;
            Settle();
            Assert.That(Texts(), Does.Contain("kämpft 25 s für euch, brennt dann durch"));
            Small.Ability.HackProgram = HackProgram.Short;
            Settle();
            Assert.That(Texts(), Does.Contain("betäubt 3 s, 25 Schockschaden"));
            Assert.That(Texts().Any(text => text.StartsWith("Kurzschluss [")), Is.True, "Der Kasten nennt den gewählten Hack.");
            Small.Ability.HackKind = HackTargetKind.Safe;
            Small.Ability.IsHackRisky = true;
            Small.Ability.CooldownTotal = 7f;
            Settle();
            Assert.That(_plan.Ui.Single(item => item.Content == "öffnet, löst Alarm aus").Color.R, Is.EqualTo(HudStyle.Amber.R));
            Small.Ability.CooldownLeft = 6f;
            Settle();
            Assert.That(Texts().Any(text => text.StartsWith("bereit in ")), Is.True);
            TextTests.Check(_plan.Ui, "Hacks");
        }

        [Test]
        public void EveryHackHasATextForEveryTarget()
        {
            var hacks = new HackTexts(new UiTexts(TestContent.Real));
            foreach (HackProgram program in System.Enum.GetValues(typeof(HackProgram)))
            {
                Assert.That(hacks.HintOf(program), Does.Not.Contain("hud.").And.Not.Empty);
                foreach (HackTargetKind kind in System.Enum.GetValues(typeof(HackTargetKind)))
                {
                    if (kind != HackTargetKind.None)
                    {
                        Assert.That(hacks.EffectOf(program, kind), Does.Not.Contain("hud.").And.Not.Empty, program + " " + kind);
                    }
                }
            }
        }

        [Test]
        public void ComingPatrolHasAMarkerAtTheEdge()
        {
            Settle();
            int before = Texts().Count(text => text.EndsWith(" m"));
            Floor.Police.PatrolPos = Big.Pos + new Vec2(3000f, 0f);
            Floor.Police.IsPatrolComing = true;
            Settle();
            Assert.That(Texts().Count(text => text.EndsWith(" m")), Is.EqualTo(before + 1));
        }

        [Test]
        public void ElevatorSaysWhatItWaitsFor()
        {
            Small.Pos = Big.Pos;
            Big.Pos = Floor.Elevator.Pos;
            _plan.View(0).Center = Floor.Elevator.Pos;
            Settle();
            Assert.That(Texts().Any(text => text.StartsWith("Aufzug zu: noch")), Is.True);
            Floor.Elevator.IsOpen = true;
            Settle();
            Assert.That(Texts(), Does.Contain("Es fehlt noch: Milo"));
            Small.Mode = PlayerMode.Downed;
            Settle();
            Assert.That(Texts(), Does.Contain("Erst aufhelfen: Milo"));
            TextTests.Check(_plan.Ui, "Aufzug");
        }

        [Test]
        public void ObjectiveShowsDistanceAndReward()
        {
            Settle();
            string reward = "Lohn " + HudPreview.RewardOf(Floor, Floor.Objectives[0]) + " Credits";
            Assert.That(Texts().Any(text => text.Contains(reward)), Is.True);
        }

        [Test]
        public void ServicesHaveASignAndADotOnTheMap()
        {
            for (int floor = 1; floor <= 5; floor++)
            {
                Start("tank", "hacker", floor);
                foreach (Station station in Floor.Stations.All.Where(station => ServiceSigns.TryColor(station.Level.Kind, out _, out _)))
                {
                    Assert.That(ServiceSigns.TryLocate(Floor, station, out Vec2 pos), Is.True);
                    _plan.View(0).Center = pos;
                    ServiceSigns.TryColor(station.Level.Kind, out string key, out Rgba color);
                    Settle();
                    Assert.That(Texts(), Does.Contain(TestContent.Real.Texts.All(key)[0]));
                    Assert.That(_plan.Ui.Any(item => item.Kind == UiKind.Panel && item.Rect.Width == 5f && item.Color.R == color.R
                        && item.Color.G == color.G), Is.True, "Punkt auf der Karte");
                    return;
                }
            }

            Assert.Fail("Auf keiner der ersten Ebenen gibt es einen Dienst mit Schild.");
        }

        [Test]
        public void BossBarShowsNumbersHelpersAndRest()
        {
            Start("tank", "hacker", 6);
            Npc boss = Floor.Npcs.First(npc => npc.IsBoss);
            boss.Status.Set(StatusKind.Stunned, 0f);
            boss.BossFight.Step = BossStep.Recover;
            boss.BossFight.StepLeft = 1.4f;
            Settle();
            Assert.That(Texts().Any(text => text.StartsWith("ERHOLT SICH")), Is.True);
            Assert.That(Texts().Any(text => text.EndsWith(" / " + (int)System.MathF.Ceiling(boss.MaxHealth))), Is.True);
            int marks = _plan.Ui.Count(item => item.Kind == UiKind.Panel && item.Rect.Width == 2f && item.Rect.Height == 15f);
            Assert.That(marks, Is.GreaterThan(0));
            TextTests.Check(_plan.Ui, "Boss");
        }

        [Test]
        public void ManyStatesShowSecondsAndStayInTheirLine()
        {
            Big.Status.Set(StatusKind.Burning, 2.2f);
            Big.Status.Set(StatusKind.Chilled, 3f);
            Big.Status.Set(StatusKind.Slowed, 3f);
            Big.Inventory.StimLeft = 6f;
            Big.Inventory.WineLeft = 25f;
            Big.MaxShield = 60f;
            Big.Shield = 30f;
            Settle();
            Assert.That(Texts(), Does.Contain("BRENNT 3s"));
            Assert.That(Texts(), Does.Contain("+30"));
            var states = _plan.Ui.Where(item => item.Kind == UiKind.Text && item.FontSize == TextFit.MinFontSize && item.Rect.Height == 18f)
                .ToList();
            for (int i = 1; i < states.Count; i++)
            {
                Assert.That(states[i].Rect.Right, Is.LessThanOrEqualTo(states[i - 1].Rect.Left), states[i].Content);
            }
        }

        /// <summary>Jeder Zustand der Tabelle ist am Kasten des Bruders zu lesen, auch einer, der erst dazukommt.</summary>
        [Test]
        public void EveryStateStandsInTheLineOfTheBrother([Values] StatusKind kind)
        {
            Settle();
            string word = TestContent.Real.Texts.All("hud." + StatusTable.Of(kind).Key)[0];
            Assert.That(Texts().Any(text => text.StartsWith(word)), Is.False);
            Big.Status.Set(kind, 3f);
            Settle();
            Assert.That(Texts().Any(text => text.StartsWith(word)), Is.True, word);
        }
    }
}
