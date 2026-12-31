using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeigt das Hauptmenü: Fortsetzen (nur mit gültigem Spielstand), Neues Spiel, Einstellungen, Steuerung, Statistik, Beenden.
    /// </summary>
    public sealed class TitleScreen : Screen
    {
        private const string ContinueId = "continue";
        private const string NewId = "new";
        private const string OptionsId = "options";
        private const string ControlsId = "controls";
        private const string QuitId = "quit";
        private const string StatisticsId = "statistics";

        private readonly SaveGame _save;
        private readonly RectF _menuBack;
        private readonly SaveSummary _summary;
        private readonly SecretCode _secret = new SecretCode();
        private readonly string[] _saveLines;
        private readonly string _version;
        private readonly MenuList _list;
        private readonly string _hint;
        private string _note;
        private float _noteLeft;
        private ConfirmDialog _overwrite;

        /// <param name="save">Gültiger Spielstand oder null.</param>
        /// <param name="note">Hinweis für die ersten Sekunden, zum Beispiel ein beschädigter Spielstand; null ohne.</param>
        /// <param name="version">Fassung des Spiels; leer ohne.</param>
        public TitleScreen(ScreenServices services, SaveGame save, string note, string version = "") : base(services)
        {
            _save = save;
            _note = note;
            _noteLeft = services.Content.Tuning.Menu.NoteSeconds;
            UiTexts texts = services.Texts;
            _version = string.IsNullOrEmpty(version) ? "" : texts.Fill("menu.version", "text", version);
            _summary = save == null ? null : new SaveSummary(services, save);
            _saveLines = save == null ? System.Array.Empty<string>() : new[] { _summary.Place, _summary.Names, _summary.Purse };
            _hint = texts.Fill("menu.title_hint", "key",
                services.Keys.Of(InputSource.Of(GameKey.Enter)) + " / " + services.Keys.Of(InputSource.Of(PadButtons.A)));
            var entries = new List<MenuEntry>();
            if (save != null)
            {
                entries.Add(MenuEntry.Action(ContinueId, texts.Get("menu.continue_run")));
            }

            entries.Add(MenuEntry.Action(NewId, texts.Get("menu.new_run")));
            entries.Add(MenuEntry.Submenu(OptionsId, texts.Get("menu.options")));
            entries.Add(MenuEntry.Submenu(ControlsId, texts.Get("menu.controls")));
            entries.Add(MenuEntry.Submenu(StatisticsId, texts.Get("menu.profile_title")));
            entries.Add(MenuEntry.Action(QuitId, texts.Get("menu.quit")));
            MenuModelStyle style = ScreenArt.Style(services);
            style.FontSize = 24f;
            _list = new MenuList(entries, new RectF(440f, 330f, 400f, 310f), style);
            _menuBack = new RectF(428f, 318f, 424f, 24f - style.RowGap + entries.Count * (style.RowHeight + style.RowGap));
        }

        // Dunkle Fläche hinter Text, der sonst vor hellen Fenstern stünde.
        private static Rgba Shade => new Rgba(6, 8, 18, 205);

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            ScreenArt.Backdrop(ui, Services, 0);
            Services.Lights.Paint(ui, Services.Seconds);
            ui.Add(UiItem.Sprite(new RectF(280f, 50f, 720f, 200f), Services.Icons.Logo, Rgba.White));
            ui.Add(TextFit.Line(new RectF(240f, 252f, 800f, 28f), texts.Get("menu.subtitle"), HudStyle.BigFont, HudStyle.Text,
                UiAlign.Center));
            NeonFrame.Rule(ui, new Vec2(ViewPlan.LogicalWidth * 0.5f, 288f), 360f);
            NeonFrame.Box(ui, Services.Icons, _menuBack, HudStyle.Cyan);
            _list.Paint(ui, Services.Seconds);
            if (_save != null && _list.Selected.Id == ContinueId)
            {
                NeonFrame.Box(ui, Services.Icons, new RectF(866f, 318f, 396f, 20f + _saveLines.Length * 26f), HudStyle.Amber);
                for (int i = 0; i < _saveLines.Length; i++)
                {
                    ui.Add(TextFit.Line(new RectF(880f, 328f + i * 26f, 368f, 26f), _saveLines[i], HudStyle.NormalFont,
                        i == 0 ? HudStyle.Amber : HudStyle.Text, UiAlign.Left, i == 0));
                }
            }

            if (_version.Length > 0)
            {
                float width = TextFit.Width(_version, HudStyle.SmallFont) + 16f;
                ui.Add(UiItem.Panel(new RectF(1268f - width, 648f, width, 20f), Shade));
                ui.Add(TextFit.Line(new RectF(1000f, 648f, 260f, 20f), _version, HudStyle.SmallFont, HudStyle.Dim, UiAlign.Right));
            }

            bool showsNote = _note != null && _noteLeft > 0f;
            ScreenArt.Footer(ui, showsNote ? _note : _hint,
                showsNote ? HudStyle.Amber : HudStyle.Dim);
            _overwrite?.Paint(ui);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            _noteLeft -= input.DeltaSeconds;
            if (_overwrite != null)
            {
                return AnswerOverwrite(_overwrite.Update(input.Shared, input.DeltaSeconds));
            }

            if (_secret.Update(input.Shared))
            {
                _note = NameSecretClass();
                _noteLeft = Services.Content.Tuning.Menu.SecretSeconds;
                Services.Sounds.Add("jingle");
                return FlowStep.UnlockSecretClass;
            }

            MenuEvent result = _list.Update(input.Shared);
            if (result.Kind != MenuEventKind.Back)
            {
                Services.Play(result.Kind);
            }

            return result.Kind == MenuEventKind.Activated ? Open(result.Entry.Id) : FlowStep.None;
        }

        private string NameSecretClass()
        {
            foreach (Core.Defs.ClassDef playable in Services.Content.Classes.All)
            {
                if (playable.IsHidden)
                {
                    return Services.Texts.Fill("menu.secret_class", "name", playable.Name);
                }
            }

            return null;
        }

        private FlowStep Open(string id)
        {
            switch (id)
            {
                case ContinueId: return FlowStep.ContinueRun;
                case OptionsId: return FlowStep.Options;
                case ControlsId: return FlowStep.Controls;
                case StatisticsId: return FlowStep.Statistics;
                case QuitId: return FlowStep.Quit;
            }

            if (_save == null)
            {
                return FlowStep.NewRun;
            }

            UiTexts texts = Services.Texts;
            _overwrite = new ConfirmDialog(Services, texts.Get("menu.overwrite_title"),
                texts.Get("menu.overwrite_text").Replace("{text}", _summary.Everything()), texts.Get("menu.overwrite_yes"),
                texts.Get("menu.cancel"), isWide: true);
            return FlowStep.None;
        }

        private FlowStep AnswerOverwrite(DialogAnswer answer)
        {
            if (answer == DialogAnswer.Open)
            {
                return FlowStep.None;
            }

            _overwrite = null;
            return answer == DialogAnswer.Yes ? FlowStep.NewRun : FlowStep.None;
        }
    }
}
