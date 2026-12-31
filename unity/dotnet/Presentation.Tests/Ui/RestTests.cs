using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft das Lagerfeuer: jeder wählt an seinem Gerät, alles passt aufs Bild, Gewähltes ist gespeichert.</summary>
    public sealed class RestTests
    {
        private const float CardHeight = 238f;

        [Test]
        public void EachBrotherChoosesHisOwnImplantOnHisOwnDevice()
        {
            AppDriver game = AtTheFire();
            RestState rest = game.Session.Run.Rest;
            string wanted = rest.OffersOf(BrotherId.Big)[1];
            game.Tap(GameKey.Right);
            game.Tap(GameKey.Enter);
            Assert.That(rest.ChosenOf(BrotherId.Big), Is.EqualTo(wanted));
            Assert.That(rest.ChosenOf(BrotherId.Small), Is.Empty);
            game.Tap(PadButtons.A);
            Assert.That(rest.ChosenOf(BrotherId.Small), Is.EqualTo(rest.OffersOf(BrotherId.Small)[0]));
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            game.Wait(1f);
            Assert.That(game.Session.Phase, Is.EqualTo(SessionPhase.Floor));
        }

        [Test]
        public void TheLogNamesOffersAndInstalledImplants()
        {
            AppDriver game = AtTheFire(new[] { "hp", "speed", "cool" });
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            game.Wait(1f);
            game.App.BookProfile();
            string log = string.Join("\n", Enumerable.Range(1, 9).Select(number =>
                game.Saves.TryLoad(SaveNames.LogPrefix + number, out string text) ? text : ""));
            string[] offers = log.Split('\n').Where(line => line.Contains("\"art\":\"rast\"")).ToArray();
            Assert.That(offers.Length, Is.GreaterThanOrEqualTo(1), log);
            Assert.That(offers.Last(), Does.Contain("hp").And.Contain("speed").And.Contain("cool"));
            string[] mods = log.Split('\n').Where(line => line.Contains("\"art\":\"mod\"")).ToArray();
            Assert.That(mods.Length, Is.EqualTo(2), log);
            Assert.That(mods.All(line => line.Contains("\"woher\":\"rast\"")), Is.True);
            Assert.That(log, Does.Contain("verlassen"), "Beim Beenden endet die Ebene auch im Protokoll.");
        }

        [Test]
        public void ChoiceCanBeTakenBackAndChangedAndOnlyTheLastCounts()
        {
            AppDriver game = AtTheFire(new[] { "hp", "speed", "cool" });
            RestState rest = game.Session.Run.Rest;
            ClassDef playable = TestContent.Db.Classes[game.Session.Run.LoadoutOf(BrotherId.Big).Class];
            Assert.That(game.Shows("Leben " + (playable.Health + 25f) + " statt " + playable.Health), Is.True, "Vorher und Nachher");
            game.Tap(GameKey.Enter);
            Assert.That(rest.ChosenOf(BrotherId.Big), Is.EqualTo("hp"));
            TextTests.Check(game.App.Frame.Ui, "gewählt");
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Escape);
            Assert.That(rest.ChosenOf(BrotherId.Big), Is.EqualTo("hp"), "erst nur nicht mehr bereit");
            game.Tap(GameKey.Escape);
            Assert.That(rest.ChosenOf(BrotherId.Big), Is.Empty);
            game.Tap(GameKey.Right);
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            game.Tap(PadButtons.A);
            game.Wait(1f);
            Assert.That(game.Session.Floor.PlayerOf(BrotherId.Big).Mods.Mods, Is.EqualTo(new[] { "speed" }));
        }

        [Test]
        public void ChoiceSurvivesQuittingAtTheFire()
        {
            AppDriver game = AtTheFire();
            game.Tap(GameKey.Enter);
            string chosen = game.Session.Run.Rest.ChosenOf(BrotherId.Big);
            Assert.That(chosen, Is.Not.Empty);
            AppDriver again = Continue(game.Saves);
            Assert.That(again.App.Screen, Is.InstanceOf<RestScreen>());
            Assert.That(again.Session.Run.Rest.ChosenOf(BrotherId.Big), Is.EqualTo(chosen));
        }

        [Test]
        public void OtherBrotherSteersForOneWithoutADevice()
        {
            AppDriver game = AtTheFire();
            game.SetPad(false);
            game.Tap(GameKey.Enter);
            Assert.That(game.Session.Run.Rest.ChosenOf(BrotherId.Small), Is.Empty, "erst wählt er für sich");
            game.Tap(GameKey.Enter);
            game.Tap(GameKey.Enter);
            Assert.That(game.Session.Run.Rest.ChosenOf(BrotherId.Small), Is.Not.Empty);
            game.Tap(GameKey.Enter);
            game.Wait(1f);
            Assert.That(game.Session.Phase, Is.EqualTo(SessionPhase.Floor));
        }

        [Test]
        public void EveryImplantFitsItsCard()
        {
            string[] mods = TestContent.Db.Mods.All.Select(mod => mod.Id).ToArray();
            for (int i = 0; i < mods.Length; i += 3)
            {
                AppDriver game = AtTheFire(mods.Skip(i).Take(3).ToArray());
                TextTests.Check(game.App.Frame.Ui, "Rast");
                foreach (string id in game.Session.Run.Rest.OffersOf(BrotherId.Big))
                {
                    ModDef mod = TestContent.Db.Mods[id];
                    UiItem[] texts = game.App.Frame.Ui.Where(item => item.Kind == UiKind.Text).ToArray();
                    UiItem name = texts.First(item => item.Content == mod.Name);
                    UiItem[] card = texts.Where(item => item.Rect.X == name.Rect.X && item.Rect.Width == name.Rect.Width
                        && item.Rect.Top >= name.Rect.Top && item.Rect.Top < name.Rect.Top + CardHeight).ToArray();
                    Assert.That(card.Length, Is.GreaterThan(1), mod.Name);
                    for (int line = 1; line < card.Length; line++)
                    {
                        Assert.That(card[line].Rect.Top, Is.GreaterThanOrEqualTo(card[line - 1].Rect.Bottom - 0.5f), mod.Name);
                    }

                    Assert.That(card.Last().Rect.Bottom, Is.LessThanOrEqualTo(name.Rect.Top + CardHeight - 72f), mod.Name);
                }
            }
        }

        // Bis zum Feuer, mit festen Angeboten; der Weg über den Spielstand lässt RestScreen sie lesen.
        private static AppDriver AtTheFire(string[] offers = null)
        {
            var saves = new MemorySaveStore();
            var game = new AppDriver(saves);
            game.StartRun();
            game.Session.Floor.Outcome = FloorOutcome.Completed;
            game.Wait(0.3f);
            offers = offers ?? TestContent.Db.Mods.All.Take(3).Select(mod => mod.Id).ToArray();
            foreach (List<string> list in game.Session.Run.Rest.OfferLists)
            {
                list.Clear();
                list.AddRange(offers);
            }

            saves.TrySave(SaveNames.Run, game.Session.CreateSave().Text);
            AppDriver again = Continue(saves);
            Assert.That(again.App.Screen, Is.InstanceOf<RestScreen>());
            return again;
        }

        private static AppDriver Continue(ISaveStore saves)
        {
            var game = new AppDriver(saves);
            game.StartRun();
            game.Tap(GameKey.Escape);
            game.Wait(0.5f);
            return game;
        }
    }
}
