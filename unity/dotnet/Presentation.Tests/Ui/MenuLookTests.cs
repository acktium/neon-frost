using System.Linq;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft den gemeinsamen Stil der Menüs: nichts scheint durch, Bilder statt nackter Zahlen, Vorspann nur einmal.</summary>
    public sealed class MenuLookTests
    {
        [Test]
        public void ThePauseHidesTheGameAndShowsBothBrothers()
        {
            var game = new AppDriver();
            game.StartRun();
            game.Wait(1f);
            Assert.That(game.Shows("Klon-Chips 2"), Is.True, "Im Spiel steht der Kasten oben rechts.");
            game.Tap(GameKey.Escape);
            Assert.That(game.App.Screen, Is.InstanceOf<PauseScreen>());
            Assert.That(game.Shows("Klon-Chips 2"), Is.False, "Vom Spiel scheint nichts durch.");
            Assert.That(Images(game).Count(key => key.StartsWith("ui/face_")), Is.EqualTo(2));
            foreach (Objective objective in game.Session.Floor.Objectives)
            {
                Assert.That(game.Shows(objective.Title.Length > 0 ? objective.Title : objective.Def.Name), Is.True);
            }
        }

        [Test]
        public void TheSelectedRowStandsOut()
        {
            var game = new AppDriver();
            UiItem[] bold = game.App.Frame.Ui.Where(item => item.Kind == UiKind.Text && item.IsBold).ToArray();
            Assert.That(bold.Select(item => item.Content), Is.EqualTo(new[] { "Neues Spiel" }));
            Assert.That(Images(game), Has.Member("ui/arrow_left").And.Member("ui/arrow_right"));
            Assert.That(bold[0].Rect.Center.X, Is.EqualTo(ViewPlan.LogicalWidth * 0.5f).Within(1f), "Das Menü steht in der Mitte.");
        }

        [Test]
        public void SearchLightsSweepSlowlyAndNeverJump()
        {
            var game = new AppDriver();
            var poses = new System.Collections.Generic.HashSet<string>();
            float before = -1f;
            for (int i = 0; i < 900; i++)
            {
                game.Frame();
                UiItem[] beams = game.App.Frame.Ui.Where(item => item.Image.Key != null && item.Image.Key.StartsWith("ui/beam_right_"))
                    .ToArray();
                Assert.That(beams.Length, Is.EqualTo(2));
                Assert.That(beams.Sum(item => (int)item.Color.A), Is.InRange(34, 40), "Beim Überblenden bleibt es gleich hell.");
                poses.UnionWith(beams.Select(item => item.Image.Key));
                float place = int.Parse(beams[0].Image.Key.Substring(14)) + beams[1].Color.A / 38f;
                Assert.That(before < 0f || System.MathF.Abs(place - before) < 0.15f, Is.True, "Sprung bei Bild " + i);
                before = place;
            }

            Assert.That(poses.Count, Is.GreaterThan(5), "Sie schwenken.");
        }

        [Test]
        public void EveryClassShowsWeaponPicturesAndBarsInsteadOfBareNumbers()
        {
            var game = new AppDriver(content: TestContent.Real);
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            for (int i = 0; i < TestContent.Real.Classes.Count; i++)
            {
                UiItem[] card = game.App.Frame.Ui.Where(item => item.Rect.Right <= 620f && item.Rect.Left >= 60f).ToArray();
                string[] texts = card.Where(item => item.Kind == UiKind.Text).Select(item => item.Content).ToArray();
                ClassDef playable = TestContent.Real.Classes.All.FirstOrDefault(known => texts.Contains(known.Name)
                    && known.Guns.Append(known.Melee).All(weapon =>
                        texts.Any(text => text.StartsWith(TestContent.Real.Weapons[weapon].Name + ": Schaden "))));
                Assert.That(playable, Is.Not.Null, string.Join("|", texts));
                int pictures = playable.Guns.Count + 1 + playable.Items.Count;
                Assert.That(card.Count(item => item.Kind == UiKind.Sprite && item.Rect.Width == 28f), Is.EqualTo(pictures), playable.Id);
                Assert.That(card.Count(item => item.Kind == UiKind.Bar && item.Fill >= 0.3f), Is.EqualTo(2), "Leben und Tempo");
                Assert.That(card.Where(item => item.Kind == UiKind.Text && item.Rect.Height >= 18f && item.Rect.Top < 580f)
                    .Max(item => item.Rect.Bottom), Is.LessThanOrEqualTo(584f), playable.Id + " läuft in den Kasten darunter");
                TextTests.Check(game.App.Frame.Ui, playable.Id);
                game.Tap(GameKey.Right);
            }
        }

        [Test]
        public void OptionsHaveOneTabPerGroupAndTheMouseOpensThem()
        {
            var game = new AppDriver();
            game.Choose(1);
            Assert.That(game.App.Screen, Is.InstanceOf<OptionsScreen>());
            Assert.That(game.Shows("Auflösung"), Is.True);
            Assert.That(game.Shows("Trefferstopp"), Is.False, "Es steht nur eine Gruppe da.");
            UiItem tab = game.App.Frame.Ui.First(item => item.Content == "Komfort");
            game.Raw.MouseLogical = tab.Rect.Center;
            game.Raw.Mouse = MouseButtons.Left;
            game.Frame();
            game.Raw.Mouse = MouseButtons.None;
            game.Wait(0.1f);
            Assert.That(game.Shows("Trefferstopp"), Is.True);
            Assert.That(game.Shows("Auflösung"), Is.False);
        }

        [Test]
        public void TheGameOverScreenStandsBeforeTheCity()
        {
            var game = new AppDriver();
            game.StartRun();
            game.Session.Floor.Outcome = FloorOutcome.Defeat;
            game.Wait(0.7f);
            Assert.That(game.App.Screen, Is.InstanceOf<EndScreen>());
            Assert.That(Images(game).Count(key => key.StartsWith("ui/skyline_")), Is.GreaterThan(4));
            Assert.That(game.Shows("Klon-Chips 2"), Is.False);
            TextTests.Check(game.App.Frame.Ui, "Game Over");
        }

        [Test]
        public void TheIntroComesOnceBeforeTheFirstRunAndCanBeSkipped()
        {
            var game = new AppDriver();
            Ready(game);
            Assert.That(game.App.Screen, Is.InstanceOf<IntroScreen>());
            Assert.That(game.Session, Is.Null);
            game.Wait(1.5f);
            Assert.That(game.Texts.Any(text => text.StartsWith("Neu-Nordheim")), Is.True);
            TextTests.Check(game.App.Frame.Ui, "Vorspann");
            game.Tap(PadButtons.B);
            Assert.That(game.App.Screen, Is.Null);
            Assert.That(game.Session, Is.Not.Null);

            game.Session.Floor.Outcome = FloorOutcome.Defeat;
            game.Wait(0.7f);
            var later = new AppDriver(game.Saves);
            Ready(later);
            Assert.That(later.Session, Is.Not.Null);
            Assert.That(later.App.Screen, Is.Null, "Beim zweiten Lauf kommt er nicht mehr.");
        }

        [Test]
        public void TheIntroCanBeReadToTheEnd()
        {
            var game = new AppDriver();
            Ready(game);
            int presses = 0;
            while (game.App.Screen is IntroScreen && presses < 60)
            {
                game.Tap(GameKey.Enter);
                TextTests.Check(game.App.Frame.Ui, "Vorspann");
                presses++;
            }

            Assert.That(presses, Is.InRange(TestContent.Real.Texts.All("dialogs.intro").Count, 59));
            Assert.That(game.Session, Is.Not.Null);
        }

        private static void Ready(AppDriver game)
        {
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            game.Wait(TestContent.Real.Tuning.Menu.StartHoldSeconds + 0.2f);
        }

        private static string[] Images(AppDriver game)
        {
            return game.App.Frame.Ui.Where(item => item.Kind == UiKind.Sprite && item.Image.Key != null).Select(item => item.Image.Key)
                .ToArray();
        }
    }
}
