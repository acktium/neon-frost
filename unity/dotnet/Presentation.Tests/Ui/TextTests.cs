using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>
    /// Prüft, dass jeder Text der Oberfläche vorhanden ist und in sein Rechteck passt. Die Breiten stehen in FontWidths; dass
    /// sie zur Schriftdatei passen, prüft FontTests.
    /// </summary>
    public sealed class TextTests
    {
        private static readonly Regex MissingKey = new Regex(@"\[[a-z0-9_]+\.[a-z0-9_.]+\]", RegexOptions.CultureInvariant);

        [Test]
        public void EveryKeyAndActionHasAName()
        {
            var texts = new UiTexts(TestContent.Db);
            var keys = new KeyNames(texts, new AppSettings(TestContent.Db));
            var names = new List<string>();
            names.AddRange(Values<GameKey>().Select(key => keys.Of(InputSource.Of(key))));
            names.AddRange(Values<MouseButtons>().Select(button => keys.Of(InputSource.Of(button))));
            names.AddRange(Values<PadButtons>().Select(button => keys.Of(InputSource.Of(button))));
            names.AddRange(Values<GameAction>().Select(action => texts.Get(KeyNames.ActionKey(action))));
            names.AddRange(Values<OptionGroup>().Select(group => texts.Get("menu.group_" + group.ToString().ToLowerInvariant())));
            Assert.That(names.Where(IsMissing), Is.Empty);
        }

        [Test]
        public void EveryKeyPlaceholderNamesARealAction()
        {
            TextTable table = TestContent.Db.Texts;
            var keys = new KeyNames(new UiTexts(TestContent.Db), new AppSettings(TestContent.Db));
            foreach (string key in table.Keys)
            {
                foreach (string text in table.All(key))
                {
                    // Unbekannte Handlungen schreibt KeyNames als [name].
                    string shown = keys.FillShared(text);
                    Assert.That(shown, Does.Not.Contain("{key:"), key);
                    Assert.That(shown.Count(c => c == '['), Is.EqualTo(text.Count(c => c == '[')), key);
                }
            }
        }

        /// <summary>Wer "Antippen statt Halten" wählt, darf nirgends lesen, dass er die Taste halten soll.</summary>
        [Test]
        public void TextsSayHoldOrPressAsChosen()
        {
            var settings = new AppSettings(TestContent.Real);
            var keys = new KeyNames(new UiTexts(TestContent.Real), settings);
            TextTable table = TestContent.Real.Texts;
            string[] texts = table.Keys.Where(key => key != "hud.prompt_hold").SelectMany(table.All)
                .Where(text => text.Contains("{key:") || text.Contains("{hold:") || text.Contains("{key}")).ToArray();
            Assert.That(texts.Count(text => keys.FillShared(text).Contains(" halten")), Is.EqualTo(7));
            settings.Set("interact_mode", "tap");
            Assert.That(texts.Select(keys.FillShared).Where(text => text.Contains(" halten")), Is.Empty);
            Assert.That(texts.Count(text => text.Contains("{hold:") && keys.FillShared(text).Contains(" drücken")), Is.EqualTo(7));
        }

        [Test]
        public void EveryMenuShowsOnlyKnownTextsThatFit()
        {
            var game = new AppDriver();
            CheckScreen(game, "Titel");
            Visit(game, "Einstellungen", 1, TestContent.Db.Options.Count + 1);
            Visit(game, "Steuerung", 2, 0);
            game.Tap(GameKey.Enter);
            CheckScreen(game, "Heldenwahl");
            game.Tap(GameKey.Enter);
            game.Tap(PadButtons.A);
            for (int i = 0; i < TestContent.Db.Classes.Count; i++)
            {
                CheckScreen(game, "Heldenwahl " + i);
                game.Tap(GameKey.Right);
                game.Tap(PadButtons.DpadLeft);
            }

            game.Tap(GameKey.Enter);
            CheckScreen(game, "einer bereit");
            game.Tap(PadButtons.A);
            CheckScreen(game, "beide bereit");
            game.Wait(TestContent.Real.Tuning.Menu.StartHoldSeconds + 0.2f);
            CheckScreen(game, "Vorspann");
            game.Tap(GameKey.Escape);
            CheckScreen(game, "Partie");
            game.Tap(GameKey.Escape);
            CheckScreen(game, "Pause");
            game.Choose(3);
            CheckScreen(game, "Rückfrage");
        }

        [Test]
        public void BindingsScreenFitsOnBothDevices()
        {
            foreach (DeviceKind device in Values<DeviceKind>())
            {
                var ui = new List<UiItem>();
                new BindingsScreen(Services(), device).Paint(ui);
                Check(ui, "Belegung " + device);
            }
        }

        [Test]
        public void EveryClassTextFitsItsCard()
        {
            foreach (ClassDef playable in TestContent.Db.Classes.All)
            {
                var ui = new List<UiItem>();
                var screen = new SelectScreen(Services(), null, playable.Id, playable.Id, 0, showsHidden: true);
                screen.Paint(ui);
                Check(ui, playable.Id);
                float lowest = ui.Where(item => item.Kind == UiKind.Text && item.FontSize <= 15f).Max(item => item.Rect.Bottom);
                Assert.That(lowest, Is.LessThanOrEqualTo(96f + 560f - 76f), playable.Id + ": Beschreibung läuft in die Bereit-Zeile");
            }
        }

        [Test]
        public void EveryDialogueLineFits()
        {
            foreach (string key in TestContent.Db.Texts.Keys.Where(key => key.StartsWith("dialogs.", StringComparison.Ordinal)))
            {
                foreach (string line in TestContent.Db.Texts.All(key))
                {
                    Assert.That(TextFit.Width(line, TextFit.SizeFor(line, 1000f, 22f)), Is.LessThanOrEqualTo(1000.5f), line);
                    Assert.That(TextFit.SizeFor(line, 1000f, 22f), Is.GreaterThanOrEqualTo(16f), line);
                }
            }
        }

        [Test]
        public void EveryNoticeAndRefusalFitsTheToast()
        {
            var texts = new UiTexts(TestContent.Db);
            var keys = new KeyNames(texts, new AppSettings(TestContent.Db));
            string[] files = { "notices.", "tips.", "wanted.", "run." };
            IEnumerable<string> shownKeys = TestContent.Db.Texts.Keys
                .Where(key => files.Any(file => key.StartsWith(file, StringComparison.Ordinal)));
            foreach (string key in shownKeys)
            {
                if (key == "tips.loading")
                {
                    continue; // Tipps der Pause brechen um.
                }

                foreach (string text in TestContent.Db.Texts.All(key))
                {
                    string shown = keys.FillShared(text);
                    Assert.That(TextFit.Width(shown, TextFit.MinFontSize), Is.LessThanOrEqualTo(HudLayout.Toast.Width - 24f), shown);
                }
            }
        }

        [Test]
        public void ErrorPageShowsEveryGermanMessage()
        {
            var problems = new ProblemList();
            for (int i = 0; i < 40; i++)
            {
                problems.Add(new ContentProblem(ProblemCode.WrongType, "Falsche Art von Wert", "weapons/datei_" + i + ".json", 3, "damage",
                    "abc", "eine Zahl", "Das Spiel startet nicht.", "Schreibe eine Zahl."));
            }

            var page = new ContentErrorPage(problems);
            string seen = "";
            for (int i = 0; i < 60; i++)
            {
                var ui = new List<UiItem>();
                page.Paint(ui);
                Check(ui, "Fehlerseite");
                seen += string.Join("\n", ui.Where(item => item.Kind == UiKind.Text).Select(item => item.Content));
                page.Update(new MenuInput(MenuButtons.Down));
            }

            Assert.That(seen, Does.Contain("datei_0.json").And.Contain("datei_39.json").And.Contain("Schreibe eine Zahl."));
        }

        internal static void Check(IEnumerable<UiItem> ui, string where)
        {
            foreach (UiItem item in ui)
            {
                if (item.Kind == UiKind.Text)
                {
                    Assert.That(IsMissing(item.Content), Is.False, where + ": " + item.Content);
                    Assert.That(TextFit.Width(item.Content, item.FontSize, item.IsBold), Is.LessThanOrEqualTo(item.Rect.Width + 0.5f),
                        where + ": zu breit: " + item.Content);
                }

                if (item.Kind == UiKind.Sprite)
                {
                    Assert.That(item.Image.Exists, Is.True, where + ": Bild fehlt: " + item.Image.Key);
                }

                bool isInside = item.Rect.Left >= -0.5f && item.Rect.Top >= -0.5f && item.Rect.Right <= ViewPlan.LogicalWidth + 0.5f
                    && item.Rect.Bottom <= ViewPlan.LogicalHeight + 0.5f;
                Assert.That(isInside, Is.True, where + ": außerhalb des Bildes: " + item.Kind + " " + item.Content + " " + item.Rect);
            }
        }

        private static void CheckScreen(AppDriver game, string where)
        {
            Check(game.App.Frame.Ui, where);
        }

        private static void Visit(AppDriver game, string where, int row, int rows)
        {
            game.Choose(row);
            for (int i = 0; i <= rows; i++)
            {
                CheckScreen(game, where + " " + i);
                game.Tap(GameKey.Down);
            }

            game.Tap(GameKey.Escape);
            for (int i = 0; i < row; i++)
            {
                game.Tap(GameKey.Up);
            }
        }

        private static ScreenServices Services()
        {
            var sprites = new SpriteCatalog();
            foreach (Core.Defs.Assets.SpriteDef sprite in TestContent.Db.Sprites.Sprites)
            {
                sprites.Add(sprite.Id);
            }

            return new ScreenServices(TestContent.Db, new AppSettings(TestContent.Db), new DeviceSeats(), sprites);
        }

        // UiTexts zeigt einen fehlenden Schlüssel als [datei.eintrag]; ein vergessener Platzhalter bleibt in {}.
        private static bool IsMissing(string text)
        {
            return MissingKey.IsMatch(text) || text.Contains("{");
        }

        private static IEnumerable<T> Values<T>()
        {
            return Enum.GetValues(typeof(T)).Cast<T>().Where(value => value.ToString() != "None");
        }
    }
}
