using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft, dass Ausrüstung sich erklärt: vor dem Nehmen, beim ersten Mal in der Hand und beim Durchblättern.</summary>
    public sealed class GearMessageTests : HudStage
    {
        private static ContentDb Content => TestContent.Real;

        [Test]
        public void FirstFindIsExplainedAndTheNextOnlyNamed()
        {
            WeaponDef gun = Content.Weapons["shotgun"];
            Assert.That(ToastAfter(Taken(Big, gun.Id)), Is.EqualTo(gun.Name + ": " + gun.Description));
            Assert.That(_hud.Lines.TextOf(0), Is.Null, "Nie zwei Meldungen für dasselbe.");
            Assert.That(ToastAfter(Taken(Small, gun.Id)), Is.Null);
            Assert.That(_hud.Lines.TextOf(1), Is.EqualTo("+ " + gun.Name));
        }

        [Test]
        public void ANewRunExplainsAgain()
        {
            Assert.That(ToastAfter(Taken(Big, "medkit")), Is.Not.Null);
            Start("tank", "hacker", 1, keepHud: true, seed: 4);
            Assert.That(ToastAfter(Taken(Big, "medkit")), Is.Not.Null);
        }

        [Test]
        public void CreditsFloatAndHaveNoLine()
        {
            Assert.That(ToastAfter(Taken(Big, PickupKeys.Credits)), Is.Null);
            Assert.That(_hud.Lines.TextOf(0), Is.Null);
        }

        [Test]
        public void ImplantIsNamedWithItsEffect()
        {
            ModDef mod = Content.Mods.All[0];
            string toast = ToastAfter(new SimEvent(SimEventKind.ModInstalled, Small.Id, key: mod.Id));
            Assert.That(toast, Is.EqualTo("Milo hat jetzt " + mod.Name + ": " + mod.Description));
        }

        [Test]
        public void ChoosingAnItemShowsItsEffectAndSwitchingShowsTheWeapon()
        {
            foreach (ItemDef item in Content.Items.All)
            {
                Settle();
                Paint(new[] { new SimEvent(SimEventKind.ItemSelected, Big.Id, key: item.Id) }, 0.01f);
                Assert.That(_hud.Lines.TextOf(0), Does.Contain(item.Name).And.Contain(item.Description));
                TextTests.Check(_plan.Ui, item.Id);
            }

            Paint(new[] { new SimEvent(SimEventKind.WeaponSwitched, Big.Id, key: "smg") }, 0.01f);
            Assert.That(_hud.Lines.TextOf(0), Is.EqualTo(Content.Weapons["smg"].Name));
        }

        [Test]
        public void LongMessagesFitTheirBoxAndStayLongEnoughToRead()
        {
            foreach (WeaponDef weapon in Content.Weapons.All)
            {
                if (ToastAfter(Taken(Big, weapon.Id)) == null)
                {
                    continue;
                }

                TextTests.Check(_plan.Ui, weapon.Id);
                Assert.That(_hud.Toasts.SecondsLeft, Is.GreaterThan(weapon.Description.Length * 0.025f), weapon.Id);
            }
        }

        [Test]
        public void EveryMessageOfRevivalAndBossNamesWho()
        {
            Assert.That(ToastAfter(new SimEvent(SimEventKind.Revived, Big.Id, Small.Id, key: "revive")), Is.EqualTo("Milo steht wieder!"));
            Assert.That(ToastAfter(new SimEvent(SimEventKind.Revived, 0, Big.Id, key: "second")), Does.StartWith("Kai: Das Zweite Herz"));
            Assert.That(ToastAfter(new SimEvent(SimEventKind.Revived, 0, Big.Id, key: "chip")), Is.Null);
            Start("tank", "hacker", 10);
            Npc boss = Floor.Npcs.First(npc => npc.IsBoss);
            Assert.That(ToastAfter(new SimEvent(SimEventKind.BossAwake, boss.Id)), Is.EqualTo(boss.Boss.Name + " erwacht!"));
        }

        [Test]
        public void NumbersInNoticesComeFromTheEvent()
        {
            Assert.That(ToastAfter(new SimEvent(SimEventKind.Notice, 0, amount: 1f, amount2: 3f, key: "notices.guard_bribed")),
                Does.EndWith("Türen: 3."));
        }

        [Test]
        public void TheFloorSignLeavesTheTopFreeOnABossFloor()
        {
            RectF sign = HudLayout.Banner(true);
            Assert.That(sign.Top, Is.GreaterThan(ViewPlan.LogicalHeight * 0.75f));
            Assert.That(sign.Bottom, Is.LessThanOrEqualTo(ViewPlan.LogicalHeight));
            Assert.That(HudLayout.Banner(false).Y, Is.EqualTo(HudLayout.Toast.Y));
            foreach (int floor in new[] { 6, 10 })
            {
                Start("tank", "hacker", floor);
                Paint(Nothing, 0.01f);
                UiItem name = _plan.Ui.First(item => item.Kind == UiKind.Text && item.Content.Contains(Floor.Def.Name));
                Assert.That(sign.Contains(name.Rect.Center), Is.True);
                TextTests.Check(_plan.Ui, "Schild " + floor);
            }
        }

        [Test]
        public void ThePromptSaysWhatIsLeftBehind()
        {
            while (Big.Weapons.GunList.Count < WeaponState.MaxGuns)
            {
                Big.Weapons.GunList.Add(new WeaponSlot(Content.Weapons["tesla"]));
            }

            Put("smg", "", Big.Pos);
            Assert.That(Prompt(), Does.Contain("Ersetzt: " + Big.Weapons.Active.Def.Name).And.Contain(FirstWords("smg")));
            Big.Weapons.GunList.RemoveAt(1 - Big.Weapons.ActiveGun);
            Big.Weapons.ActiveGun = 0;
            Assert.That(Prompt(), Does.Not.Contain("Ersetzt").And.Contain(FirstWords("smg")));
        }

        [Test]
        public void TwoPromptsNeverCoverEachOther()
        {
            for (int gap = 0; gap <= 120; gap += 20)
            {
                Small.Pos = Big.Pos + new Vec2(gap, 0f);
                Put("shotgun", "", Big.Pos);
                Floor.PickupList.Add(new Pickup(Floor.NextId(), "medkit") { Pos = Small.Pos, PrevPos = Small.Pos, Amount = 1 });
                Settle();
                UiItem[] prompts = _plan.Ui.Where(item => item.Kind == UiKind.Text && item.Content.StartsWith("[")).ToArray();
                for (int i = 1; i < prompts.Length; i++)
                {
                    Assert.That(prompts[i].Rect.Overlaps(prompts[0].Rect), Is.False, gap + " px");
                }
            }
        }

        private static string FirstWords(string weapon)
        {
            return string.Join(" ", Content.Weapons[weapon].Description.Split(' ').Take(2));
        }

        private void Put(string item, string mod, Vec2 pos)
        {
            Floor.PickupList.Clear();
            Floor.PickupList.Add(new Pickup(Floor.NextId(), item) { Pos = pos, PrevPos = pos, Amount = 1, Mod = mod });
        }

        private string Prompt()
        {
            Settle();
            return string.Join(" ", Texts());
        }

        private static SimEvent Taken(Player player, string item)
        {
            return new SimEvent(SimEventKind.PickedUp, player.Id, pos: player.Pos, amount: 1f, key: item);
        }
    }
}
