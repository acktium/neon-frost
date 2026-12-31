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

        private readonly List<OptionDef> _options = new List<OptionDef>();
        private readonly List<MenuEntry> _entries = new List<MenuEntry>();
        private readonly TextBlock _help = new TextBlock();
        private MenuList _list;
        private ConfirmDialog _reset;

        public OptionsScreen(ScreenServices services) : base(services)
        {
            _options.AddRange(services.Content.Options.All);
            _options.Sort(Compare);
            Build(null);
        }

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            ScreenArt.Veil(ui);
            ScreenArt.Title(ui, texts.Get("menu.options"));
            int selected = _list.SelectedIndex;
            if (selected >= 0 && selected < _options.Count)
            {
                ui.Add(UiItem.Text(new RectF(190f, 78f, 900f, 28f), texts.Get(GroupKey(_options[selected].Group)), HudStyle.BigFont - 2f,
                    HudStyle.Amber, UiAlign.Center));

                // Nicht alle Zeilen passen aufs Bild; die Zahl zeigt, dass es weitergeht.
                ui.Add(UiItem.Text(new RectF(890f, 78f, 200f, 28f), texts.Fill("menu.stat_of", selected + 1, _options.Count),
                    HudStyle.NormalFont, HudStyle.Dim, UiAlign.Right));
            }

            _list.Paint(ui);
            if (_list.Selected != null)
            {
                _help.Paint(ui, _list.Selected.Help, new RectF(190f, 642f, 900f, 50f), HudStyle.NormalFont, HudStyle.Text, UiAlign.Center);
            }

            _reset?.Paint(ui);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (_reset != null)
            {
                AnswerReset(_reset.Update(input.Shared, input.DeltaSeconds));
                return FlowStep.None;
            }

            int before = _list.Selected.Value;
            MenuEvent result = _list.Update(input.Shared);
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
            _list = new MenuList(_entries, new RectF(190f, 114f, 900f, 520f), new MenuModelStyle(), selectedId);
        }
    }
}
