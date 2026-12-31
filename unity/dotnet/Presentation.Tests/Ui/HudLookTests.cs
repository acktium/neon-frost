using System.Linq;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft, was die Kästen im Spiel auf einen Blick sagen: Gesicht, Waffenname, alle Aufträge, Phase, Ziele.</summary>
    public sealed class HudLookTests : HudStage
    {
        [Test]
        public void EveryClassHasAFaceAndTheWeaponItsName()
        {
            foreach (ClassDef playable in TestContent.Real.Classes.All)
            {
                Start(playable.Id, playable.Id, 1);
                Settle();
                Assert.That(_plan.Ui.Count(item => item.Image.Key == "ui/face_big_" + playable.Id), Is.EqualTo(1), playable.Id);
                Assert.That(_plan.Ui.Count(item => item.Image.Key == "ui/face_small_" + playable.Id), Is.EqualTo(1), playable.Id);
                Assert.That(Texts(), Has.Member(Big.Weapons.Active.Def.Name));
                TextTests.Check(_plan.Ui, playable.Id);
            }
        }

        [Test]
        public void EveryWeaponNameFitsThePanel()
        {
            foreach (WeaponDef weapon in TestContent.Real.Weapons.All.Where(weapon => weapon.Kind != WeaponKind.Melee))
            {
                Big.Weapons.GunList[0] = new WeaponSlot(weapon);
                Big.Weapons.ActiveGun = 0;
                Settle();
                Assert.That(Texts(), Has.Member(weapon.Name));
                TextTests.Check(_plan.Ui, weapon.Id);
            }
        }

        [Test]
        public void AllOpenObjectivesStandInTheBoxWithTheClosedElevator()
        {
            for (int floor = 1; floor <= 10; floor++)
            {
                Start("tank", "hacker", floor);
                Settle();
                Objective[] open = Floor.Objectives.Where(objective => !objective.IsResolved).ToArray();
                foreach (Objective objective in open)
                {
                    Assert.That(Texts(), Has.Member(objective.Title.Length > 0 ? objective.Title : objective.Def.Name), "Ebene " + floor);
                }

                Assert.That(Texts().Any(text => text.StartsWith("Aufzug zu")), Is.EqualTo(open.Length > 0), "Ebene " + floor);
                Assert.That(HudLayout.ObjectiveOf(open.Length).Right, Is.LessThan(HudLayout.Toast.Left));
                TextTests.Check(_plan.Ui, "Ebene " + floor);
            }

            Floor.Elevator.IsOpen = true;
            Settle();
            Assert.That(Texts().Any(text => text.StartsWith("Aufzug zu")), Is.False);
        }

        [Test]
        public void TheMapShowsTheClosedElevatorAndLargeGoals()
        {
            Settle();
            Assert.That(_plan.Ui.Count(IsCore), Is.EqualTo(1), "dunkler Kern: noch zu");
            Floor.Elevator.IsOpen = true;
            Settle();
            Assert.That(_plan.Ui.Any(IsCore), Is.False);
            Assert.That(_plan.Ui.Count(item => item.Kind == UiKind.Panel && item.Rect.Width == 7f && item.Rect.Height == 7f),
                Is.EqualTo(3), "beide Brüder und der Aufzug");
        }

        [Test]
        public void TheBossBarNamesThePhase()
        {
            Start("tank", "hacker", 6);
            Npc boss = Floor.Npcs.First(npc => npc.IsBoss);
            Big.Pos = boss.Pos + new Vec2(120f, 0f);
            Small.Pos = boss.Pos + new Vec2(160f, 0f);
            boss.BossFight.Step = BossStep.Recover;
            Settle();
            Assert.That(Texts(), Has.Member("Phase 1 von " + boss.Boss.Phases.Count));
            boss.BossFight.Phase = 1;
            Settle();
            Assert.That(Texts(), Has.Member("Phase 2 von " + boss.Boss.Phases.Count));
            TextTests.Check(_plan.Ui, "Boss");
        }

        private static bool IsCore(UiItem item)
        {
            return item.Kind == UiKind.Panel && item.Rect.Width == 3f && item.Rect.Height == 3f
                && item.Color.Equals(new Rgba(5, 7, 16, 230));
        }
    }
}
