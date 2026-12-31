using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft Blättern, Werte ändern, Maus und Zeichnen der Menüliste.</summary>
    public sealed class MenuListTests
    {
        private MenuEntry _resume;
        private MenuEntry _locked;
        private MenuEntry _split;
        private MenuEntry _volume;
        private MenuEntry _more;
        private MenuList _menu;

        [SetUp]
        public void SetUp()
        {
            _resume = MenuEntry.Action("resume", "Weiter");
            _locked = MenuEntry.Action("restart", "Ebene neu starten");
            _locked.Enabled = false;
            _split = MenuEntry.Choice("split", "Bildschirm", new[] { "Dynamisch", "Immer geteilt", "Nie geteilt" }, 0);
            _volume = MenuEntry.Slider("volume", "Musik", 0, 100, 10, 90, " %");
            _more = MenuEntry.Submenu("options", "Optionen");
            _menu = Create(new RectF(100f, 100f, 800f, 400f));
        }

        [Test]
        public void SkipsLockedEntriesAndWraps()
        {
            Assert.That(_menu.Selected, Is.SameAs(_resume));
            Assert.That(Press(MenuButtons.Down).Kind, Is.EqualTo(MenuEventKind.Moved));
            Assert.That(_menu.Selected, Is.SameAs(_split));
            Press(MenuButtons.Up);
            Press(MenuButtons.Up);
            Assert.That(_menu.Selected, Is.SameAs(_more));
            Press(MenuButtons.Down);
            Assert.That(_menu.Selected, Is.SameAs(_resume));
        }

        [Test]
        public void ChoiceWrapsAndSliderStops()
        {
            _menu.Select("split");
            Assert.That(Press(MenuButtons.Left).Entry, Is.SameAs(_split));
            Assert.That(_split.ValueText, Is.EqualTo("Nie geteilt"));
            Press(MenuButtons.Right);
            Assert.That(_split.Value, Is.EqualTo(0));

            _menu.Select("volume");
            Assert.That(Press(MenuButtons.Right).Kind, Is.EqualTo(MenuEventKind.Changed));
            Assert.That(_volume.ValueText, Is.EqualTo("100 %"));
            Assert.That(Press(MenuButtons.Right).Kind, Is.EqualTo(MenuEventKind.None));
            Assert.That(_volume.Value, Is.EqualTo(100));
        }

        [Test]
        public void ConfirmActivatesActionsAndSwitchesToggles()
        {
            Assert.That(Press(MenuButtons.Confirm).Kind, Is.EqualTo(MenuEventKind.Activated));
            MenuEntry toggle = MenuEntry.Toggle("shake", "Wackeln", false);
            var menu = new MenuList(new[] { toggle }, new RectF(0f, 0f, 600f, 100f), new MenuModelStyle());
            Assert.That(menu.Update(new MenuInput(MenuButtons.Confirm)).Kind, Is.EqualTo(MenuEventKind.Changed));
            Assert.That(toggle.ValueText, Is.EqualTo("An"));
        }

        [Test]
        public void BackWinsOverConfirm()
        {
            Assert.That(Press(MenuButtons.Back | MenuButtons.Confirm).Kind, Is.EqualTo(MenuEventKind.Back));
        }

        [Test]
        public void SelectionLeavesEntryThatGetsLocked()
        {
            _resume.Enabled = false;
            Assert.That(Press(MenuButtons.Confirm).Kind, Is.EqualTo(MenuEventKind.Changed));
            Assert.That(_menu.Selected, Is.SameAs(_split));
        }

        [Test]
        public void MenuWithoutFreeEntryOnlyKnowsBack()
        {
            var menu = new MenuList(new[] { _locked }, new RectF(0f, 0f, 600f, 100f), new MenuModelStyle());
            Assert.That(menu.Selected, Is.Null);
            Assert.That(menu.Update(new MenuInput(MenuButtons.Confirm | MenuButtons.Down)).Kind, Is.EqualTo(MenuEventKind.None));
            Assert.That(menu.Update(new MenuInput(MenuButtons.Back)).Kind, Is.EqualTo(MenuEventKind.Back));
        }

        [Test]
        public void PointerSelectsClicksAndRespectsLock()
        {
            Assert.That(Point(4, false).Kind, Is.EqualTo(MenuEventKind.Moved));
            Assert.That(Point(4, true).Kind, Is.EqualTo(MenuEventKind.Activated));
            Assert.That(Point(1, true).Kind, Is.EqualTo(MenuEventKind.Denied));
            Assert.That(_menu.Selected, Is.SameAs(_more));
        }

        [Test]
        public void ClickOnSliderSetsValue()
        {
            List<UiItem> items = Paint(_menu);
            UiItem bar = items.Single(item => item.Kind == UiKind.Bar);
            var point = new Vec2(bar.Rect.Left + bar.Rect.Width * 0.31f, bar.Rect.Center.Y);
            _menu.Update(new MenuInput(MenuButtons.None, point, true, true, true));
            Assert.That(_volume.Value, Is.EqualTo(30));
        }

        [Test]
        public void RestingPointerDoesNotFightTheKeys()
        {
            Vec2 onFirst = _menu.RowRect(0).Center;
            _menu.Update(new MenuInput(MenuButtons.Down, onFirst, true, false, false));
            Assert.That(_menu.Selected, Is.SameAs(_split));
        }

        [Test]
        public void ScrollsSoSelectionStaysInsideArea()
        {
            var area = new RectF(100f, 100f, 800f, 90f);
            MenuList menu = Create(area);
            for (int i = 0; i < 12; i++)
            {
                RectF row = menu.RowRect(menu.SelectedIndex);
                Assert.That(row.Top, Is.GreaterThanOrEqualTo(area.Top));
                Assert.That(row.Bottom, Is.LessThanOrEqualTo(area.Bottom));
                Assert.That(Paint(menu).All(item => item.Rect.Top >= area.Top && item.Rect.Bottom <= area.Bottom), Is.True);
                menu.Update(new MenuInput(i < 6 ? MenuButtons.Down : MenuButtons.Up));
            }
        }

        [Test]
        public void SelectedIdIsPreselected()
        {
            var menu = new MenuList(new[] { _resume, _more }, new RectF(0f, 0f, 600f, 100f), new MenuModelStyle(), "options");
            Assert.That(menu.Selected, Is.SameAs(_more));
        }

        private MenuList Create(RectF area)
        {
            return new MenuList(new[] { _resume, _locked, _split, _volume, _more }, area, new MenuModelStyle());
        }

        private static List<UiItem> Paint(MenuList menu)
        {
            var items = new List<UiItem>();
            menu.Paint(items);
            return items;
        }

        private MenuEvent Press(MenuButtons buttons)
        {
            return _menu.Update(new MenuInput(buttons));
        }

        private MenuEvent Point(int row, bool click)
        {
            return _menu.Update(new MenuInput(MenuButtons.None, _menu.RowRect(row).Center, true, true, click));
        }
    }
}
