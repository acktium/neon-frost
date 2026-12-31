using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeigt alle Einstellungen aus Content/options. Eine neue Option ist dort eine Datei und hier nichts. Jede Änderung
    /// wirkt sofort; AppFlow speichert sie.
    /// </summary>
    public sealed class OptionsScreen : Screen
    {
        private const string ResetId = "@reset";
        private const string BackId = "@back";

        // Ab so vielen Stufen (Lautstärken, Zoom) hält die Wahl am Ende an, damit "lauter" nie plötzlich stumm wird.
        private const int StopsAtEndFrom = 5;

        private const float TabTop = 84f;
        private const float TabHeight = 38f;

        private readonly RectF _box = new RectF(190f, 76f, 900f, 576f);
        private readonly OptionGroup[] _groups = (OptionGroup[])System.Enum.GetValues(typeof(OptionGroup));
        private readonly List<OptionDef> _options = new List<OptionDef>();
        private readonly List<MenuEntry> _entries = new List<MenuEntry>();
        private readonly TextBlock _help = new TextBlock();
        private readonly MenuModelStyle _style;
        private readonly string _back;
        private MenuList _list;
        private int _shownGroup;
        private ConfirmDialog _reset;

        public OptionsScreen(ScreenServices services) : base(services)
        {
            _options.AddRange(services.Content.Options.All);
            _options.Sort(Compare);
            _style = ScreenArt.Style(services);
            _style.IsCentered = false;
            _back = ScreenArt.BackHint(services);
            Build(null);
        }

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            ScreenArt.Veil(ui);
            ScreenArt.Title(ui, texts.Get("menu.options"));
            NeonFrame.Box(ui, Services.Icons, _box, HudStyle.Cyan);
            for (int i = 0; i < _groups.Length; i++)
            {
                PaintTab(ui, TabOf(i), texts.Get(GroupKey(_groups[i])), i == _shownGroup);
            }

            _list.Paint(ui, Services.Seconds);
            PaintHelp(ui);
            ScreenArt.Footer(ui, _back, HudStyle.Dim);

            _reset?.Paint(ui);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (_reset != null)
            {
                AnswerReset(_reset.Update(input.Shared, input.DeltaSeconds));
                return FlowStep.None;
            }

            int tab = input.Shared.PointerClicked ? TabAt(input.Shared.Pointer) : -1;
            if (tab >= 0)
            {
                _list.Select(_entries[StartOf(tab)].Id);
                ShowGroup();
                Services.Play(MenuEventKind.Moved);
                return FlowStep.None;
            }

            int before = _list.Selected.Value;
            MenuEvent result = _list.Update(input.Shared);
            ShowGroup();
            if (result.Kind == MenuEventKind.Changed && !Apply(result.Entry, before))
            {
                return FlowStep.None;
            }

            Services.Play(result.Kind);
            if (result.Kind == MenuEventKind.Activated && result.Entry.Id == ResetId)
            {
                UiTexts texts = Services.Texts;
                _reset = new ConfirmDialog(Services, texts.Get("menu.reset_title"), texts.Get("menu.reset_text"),
                    texts.Get("menu.reset_yes"), texts.Get("menu.cancel"));
                return FlowStep.None;
            }

            return result.Kind == MenuEventKind.Back || result.Kind == MenuEventKind.Activated ? FlowStep.Close : FlowStep.None;
        }

        private static int Compare(OptionDef a, OptionDef b)
        {
            int group = a.Group.CompareTo(b.Group);
            int order = a.Order.CompareTo(b.Order);
            return group != 0 ? group : order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        }

        private static string GroupKey(OptionGroup group)
        {
            return "menu.group_" + group.ToString().ToLowerInvariant();
        }

        // Falsch, wenn die Wahl am Ende angeschlagen wäre; dann bleibt der alte Wert.
        private bool Apply(MenuEntry entry, int before)
        {
            bool hasWrapped = entry.Max >= StopsAtEndFrom - 1
                && System.Math.Abs(entry.Value - before) == entry.Max;
            if (hasWrapped && ReferenceEquals(entry, _list.Selected))
            {
                entry.Value = before;
                return false;
            }

            Services.Settings.Set(entry.Id, OfferedBy(Services.Content.Options[entry.Id])[entry.Value].Id);
            return true;
        }

        private List<OptionChoiceDef> OfferedBy(OptionDef option)
        {
            var offered = new List<OptionChoiceDef>();
            foreach (OptionChoiceDef choice in option.Choices)
            {
                if (Services.Settings.IsOffered(option.Id, choice.Id))
                {
                    offered.Add(choice);
                }
            }

            return offered;
        }

        private void AnswerReset(DialogAnswer answer)
        {
            if (answer == DialogAnswer.Open)
            {
                return;
            }

            _reset = null;
            if (answer == DialogAnswer.Yes)
            {
                Services.Settings.Reset();
                Build(ResetId);
            }
        }

        private void Build(string selectedId)
        {
            _entries.Clear();
            foreach (OptionDef option in _options)
            {
                var names = new List<string>();
                int chosen = 0;
                foreach (OptionChoiceDef choice in OfferedBy(option))
                {
                    chosen = choice.Id == Services.Settings.Choice(option.Id) ? names.Count : chosen;
                    names.Add(choice.Name);
                }

                MenuEntry entry = MenuEntry.Choice(option.Id, option.Name, names, chosen);
                entry.Help = option.Help;
                _entries.Add(entry);
            }

            _entries.Add(MenuEntry.Action(ResetId, Services.Texts.Get("menu.reset_options")));
            _entries.Add(MenuEntry.Action(BackId, Services.Texts.Get("menu.back")));
            _list = new MenuList(_entries, new RectF(_box.X + 20f, TabTop + TabHeight + 14f, _box.Width - 40f, 428f), _style, selectedId);
            ShowGroup();
        }

        // Die beiden letzten Zeilen (Vorgabe, Zurück) stehen im letzten Reiter.
        private void ShowGroup()
        {
            int selected = System.Math.Max(0, _list.SelectedIndex);
            _shownGroup = _groups.Length - 1;
            while (_shownGroup > 0 && StartOf(_shownGroup) > selected)
            {
                _shownGroup--;
            }

            _list.ShowOnly(StartOf(_shownGroup), _shownGroup == _groups.Length - 1 ? _entries.Count : StartOf(_shownGroup + 1));
        }

        private int StartOf(int group)
        {
            int start = _options.FindIndex(option => option.Group >= _groups[group]);
            return start < 0 ? _options.Count : start;
        }

        private RectF TabOf(int group)
        {
            float width = (_box.Width - 40f) / _groups.Length;
            return new RectF(_box.X + 20f + group * width, TabTop, width - 6f, TabHeight);
        }

        private int TabAt(Vec2 pointer)
        {
            for (int i = 0; i < _groups.Length; i++)
            {
                if (TabOf(i).Contains(pointer))
                {
                    return i;
                }
            }

            return -1;
        }

        private void PaintTab(List<UiItem> ui, RectF tab, string name, bool isShown)
        {
            ui.Add(UiItem.Panel(tab, isShown ? _style.SelectedRow : _style.Row));
            NeonFrame.Border(ui, tab, isShown ? HudStyle.Cyan : HudStyle.Dim);
            if (isShown)
            {
                ui.Add(UiItem.Panel(new RectF(tab.X, tab.Bottom - 3f, tab.Width, 3f), HudStyle.Cyan));
            }

            ui.Add(TextFit.Line(tab, name, HudStyle.NormalFont + 2f, isShown ? Rgba.White : HudStyle.Dim, UiAlign.Center, isShown));
        }

        private void PaintHelp(List<UiItem> ui)
        {
            if (_list.Selected != null && _list.Selected.Help.Length > 0)
            {
                var place = new RectF(_box.X + 20f, _box.Bottom - 66f, _box.Width - 40f, 54f);
                ui.Add(UiItem.Panel(place, new Rgba(6, 9, 20, 200)));
                NeonFrame.Border(ui, place, HudStyle.Dim);
                float height = _help.Fit(_list.Selected.Help, place.Width - 32f, HudStyle.NormalFont);
                _help.PaintFitted(ui, new RectF(place.X + 16f, place.Center.Y - height * 0.5f, place.Width - 32f, height), HudStyle.Text,
                    UiAlign.Center);
            }
        }
    }
}
