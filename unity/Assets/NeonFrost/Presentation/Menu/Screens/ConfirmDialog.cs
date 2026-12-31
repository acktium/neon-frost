using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Nennt die Antwort auf eine Rückfrage.</summary>
    public enum DialogAnswer
    {
        Open,
        Yes,
        No
    }

    /// <summary>
    /// Fragt nach, bevor etwas verloren geht. Abbrechen ist vorgewählt, Zurück bricht immer ab. Der Bildschirm, der ihn
    /// öffnet, führt ihn und entscheidet, was Ja bedeutet.
    /// </summary>
    public sealed class ConfirmDialog
    {
        private const string YesId = "yes";
        private const string NoId = "no";
        private const float LockSeconds = 0.15f;

        private const float ShortTextHeight = 90f;
        private const float OtherHeight = 180f;
        private const float WideWidth = 840f;

        private readonly ScreenServices _services;
        private readonly string _title;
        private readonly string _text;
        private readonly RectF _box;
        private readonly TextBlock _block = new TextBlock();
        private readonly MenuList _list;
        private float _age;

        /// <param name="isWide">Für lange Texte: breiter, und so hoch, wie der Text es braucht.</param>
        public ConfirmDialog(ScreenServices services, string title, string text, string yes, string no, bool isWide = false)
        {
            float width = isWide ? WideWidth : 600f;
            float textHeight = TextFit.Wrap(text, width - 60f, HudStyle.NormalFont + 1f).Count
                * TextFit.LineHeight(HudStyle.NormalFont + 1f);
            float height = OtherHeight + System.Math.Max(ShortTextHeight, textHeight);
            _box = new RectF((ViewPlan.LogicalWidth - width) * 0.5f, 355f - height * 0.5f, width, height);
            _services = services;
            _title = title;
            _text = text;
            var entries = new[] { MenuEntry.Action(NoId, no), MenuEntry.Action(YesId, yes) };
            _list = new MenuList(entries, new RectF(_box.X + 90f, _box.Bottom - 104f, _box.Width - 180f, 90f), new MenuModelStyle(), NoId);
        }

        public DialogAnswer Update(in MenuInput input, float deltaSeconds)
        {
            _age += deltaSeconds;
            if (_age < LockSeconds)
            {
                return DialogAnswer.Open;
            }

            MenuEvent result = _list.Update(input);
            _services.Play(result.Kind);
            if (result.Kind == MenuEventKind.Back)
            {
                return DialogAnswer.No;
            }

            return result.Kind != MenuEventKind.Activated ? DialogAnswer.Open
                : result.Entry.Id == YesId ? DialogAnswer.Yes : DialogAnswer.No;
        }

        public void Paint(List<UiItem> ui)
        {
            ui.Add(UiItem.Panel(ScreenArt.Whole, new Rgba(0, 0, 0, 150)));
            ui.Add(UiItem.Panel(_box, new Rgba(16, 22, 42, 250)));
            ui.Add(UiItem.Panel(new RectF(_box.X, _box.Y, _box.Width, 4f), HudStyle.Amber));
            ui.Add(TextFit.Line(new RectF(_box.X + 20f, _box.Y + 14f, _box.Width - 40f, 36f), _title, 24f, HudStyle.Amber, UiAlign.Center));
            _block.Paint(ui, _text, new RectF(_box.X + 30f, _box.Y + 62f, _box.Width - 60f, 90f), HudStyle.NormalFont + 1f, HudStyle.Text,
                UiAlign.Center);
            _list.Paint(ui);
        }
    }
}
