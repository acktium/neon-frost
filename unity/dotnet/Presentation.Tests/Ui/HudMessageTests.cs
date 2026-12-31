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
    /// <summary>Prüft, dass die Meldungen in der Mitte wer, wann, wo und warum nennen und sich nicht wiederholen.</summary>
    public sealed class HudMessageTests : HudStage
    {
        [Test]
        public void ReinforcementAndPatrolTellWhoWhenAndWhere()
        {
            Assert.That(ToastAfter(new SimEvent(SimEventKind.Reinforcement, amount: 2f, amount2: 8f)), Does.Contain("2 Mann in 8 s"));
            Assert.That(ToastAfter(Stage("soon", 4f)), Does.Contain("4 s"));
            Assert.That(ToastAfter(Stage("arrived", 0f)), Does.Contain("aus Osten"));
            Assert.That(ToastAfter(Stage("cancelled", 0f)), Does.Contain("gelöscht"));
            Assert.That(ToastAfter(new SimEvent(SimEventKind.PatrolAnnounced, pos: Big.Pos + new Vec2(0f, -900f), amount: 4f)),
                Does.Contain("Streife").And.Contain("4 s").And.Contain("aus Norden"));
        }

        [Test]
        public void StarsNameTheReasonAndSuspicionSpeaksOnlyOnce()
        {
            var crime = new SimEvent(SimEventKind.Crime, Big.Id, 0, Big.Pos, amount: 2f, key: "theft");
            Assert.That(ToastAfter(crime), Does.Contain("2 Leute"));
            Assert.That(ToastAfter(crime), Is.Null, "Erst nach der Pause wieder.");
            _session.Run.Wanted.Stars = 1;
            _session.Run.Wanted.ChaseLeft = 11.2f;
            Assert.That(ToastAfter(new SimEvent(SimEventKind.WantedChanged, amount: 1f)), Is.EqualTo("Streife sucht euch: Diebstahl"));
            Assert.That(Texts(), Does.Contain("noch 12 s"));
        }

        [Test]
        public void OnlyARealRaidIsCalledARaid()
        {
            var patrol = new SimEvent(SimEventKind.PatrolAnnounced, pos: Big.Pos, amount: 11f);
            var raid = new SimEvent(SimEventKind.PatrolAnnounced, pos: Big.Pos, amount: 11f, amount2: 1f);
            Assert.That(ToastAfter(patrol), Does.Contain("Streife").And.Not.Contain("Razzia"));
            Assert.That(ToastAfter(raid), Does.Contain("Razzia in 11 s"));
            foreach (string key in TestContent.Real.Texts.Keys.Where(key => !key.StartsWith("notices.raid")))
            {
                Assert.That(TestContent.Real.Texts.All(key).Any(text => text.Contains("Razzi")), Is.False, key);
            }
        }

        [Test]
        public void ChipsSayWhereTheyComeFrom()
        {
            Assert.That(ToastAfter(Chip("used", -1f)), Does.Contain("verbraucht"));
            Assert.That(ToastAfter(Chip("bought", 1f)), Does.Contain("gekauft"));
            Assert.That(ToastAfter(Chip("boss", 1f)), Does.Contain("Boss besiegt"));
        }

        [Test]
        public void SetbackInTheTowerNamesTheStage()
        {
            Start("tank", "hacker", 10);
            string said = ToastAfter(new SimEvent(SimEventKind.FellBack, amount: 10f, amount2: 50f));
            Assert.That(said, Does.Contain("zurück auf Etage 5").And.Contain("50"));
        }

        [Test]
        public void SetbackIsAnnouncedOnTheGroundAndExplainedAfterwards()
        {
            Start("tank", "hacker", 3);
            _session.Run.Chips = 0;
            _session.Run.Credits = 100;
            Big.Mode = PlayerMode.Downed;
            Small.Mode = PlayerMode.Downed;
            Settle();
            Assert.That(Texts().Count(text => text.Contains("eine Ebene zurück")), Is.EqualTo(2));
            TextTests.Check(_plan.Ui, "am Boden");
            string said = ToastAfter(new SimEvent(SimEventKind.FellBack, amount: 2f, amount2: 50f));
            Assert.That(said, Does.Contain("Ebene 2").And.Contain("50 Credits"));
        }

        [Test]
        public void WeatherNamesItsEffect()
        {
            Assert.That(ToastAfter(new SimEvent(SimEventKind.WeatherChanged, key: "regen")),
                Is.EqualTo("Wetter: Eisregen - dämpft Schritte und Schüsse"));
            Assert.That(ToastAfter(new SimEvent(SimEventKind.WeatherChanged, key: "bewoelkt")), Is.EqualTo("Wetter: Wolken ziehen auf"));
        }

        [Test]
        public void AbilityExplainsItselfOncePerRun()
        {
            var used = new SimEvent(SimEventKind.AbilityUsed, Big.Id, pos: Big.Pos, key: "tank");
            Assert.That(ToastAfter(used), Does.Contain(Big.Class.AbilityHint));
            Assert.That(ToastAfter(used), Is.Null);
            Start("tank", "hacker", 1, keepHud: true, seed: 4);
            Assert.That(ToastAfter(used), Does.Contain(Big.Class.AbilityHint), "Neuer Lauf, neuer Hinweis.");
        }

        [Test]
        public void ARestoredFloorOfTheSameRunRepeatsNoHint()
        {
            var used = new SimEvent(SimEventKind.AbilityUsed, Big.Id, pos: Big.Pos, key: "tank");
            Assert.That(ToastAfter(used), Does.Contain(Big.Class.AbilityHint));
            _session = GameSession.Resume(TestContent.Real, _session.CreateSave(), new RunOptions());
            Assert.That(ToastAfter(used), Is.Null, "Dieselbe Ebene noch einmal ist kein neuer Lauf.");
        }

        [Test]
        public void ReinforcementWithoutAnEntranceSaysThatItKeepsSearching()
        {
            Assert.That(ToastAfter(Stage("searching", 0f)), Does.Contain("sucht weiter"));
            Assert.That(ToastAfter(Stage("soon", 4f)), Does.Contain("gemeldeten Ort"));
            Assert.That(ToastAfter(Stage("cancelled", 0f)), Does.Contain("Alarm gelöscht"));
        }

        [Test]
        public void EveryAbilityHintFitsTheToast()
        {
            foreach (ClassDef playable in TestContent.Real.Classes.All)
            {
                string text = playable.AbilityName + ": " + playable.AbilityHint;
                Assert.That(TextFit.Width(text, TextFit.MinFontSize), Is.LessThanOrEqualTo(HudLayout.Toast.Width - 24f), text);
            }
        }

        [Test]
        public void GamepadComingBackIsReported()
        {
            var raw = new RawInput();
            raw.Pad(0).Connected = false;
            _seats.Update(raw);
            Assert.That(ToastAfter(default), Is.Null);
            raw.Pad(0).Connected = true;
            raw.Pad(0).DeviceId = 4;
            _seats.Update(raw);
            Paint(Nothing, 0.01f);
            Assert.That(_hud.Toasts.Current, Does.Contain("Gamepad"));
        }

        private static SimEvent Chip(string reason, float change)
        {
            return new SimEvent(SimEventKind.ChipsChanged, amount: change, amount2: 1f, key: reason);
        }

        private SimEvent Stage(string key, float seconds)
        {
            return new SimEvent(SimEventKind.ReinforcementStage, pos: Big.Pos + new Vec2(900f, 0f), amount: 2f, amount2: seconds, key: key);
        }
    }
}
