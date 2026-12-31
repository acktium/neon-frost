using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Baut die Bildschirme, die sich über andere legen und an der Partie nichts ändern, und nennt den Grund einer Pause.
    /// </summary>
    internal sealed class SideScreens
    {
        private readonly ScreenServices _services;
        private readonly ProfileBook _book;

        public SideScreens(ScreenServices services, ProfileBook book)
        {
            _services = services;
            _book = book;
        }

        /// <summary>Der gewünschte Bildschirm; null, wenn der Schritt keinen solchen meint.</summary>
        public Screen Open(FlowStep step)
        {
            switch (step)
            {
                case FlowStep.Options:
                    return new OptionsScreen(_services);
                case FlowStep.Controls:
                    return new ControlsScreen(_services);
                case FlowStep.BindKeyboard:
                    return new BindingsScreen(_services, DeviceKind.KeyboardMouse);
                case FlowStep.BindPad:
                    return new BindingsScreen(_services, DeviceKind.Gamepad);
                case FlowStep.Statistics:
                    return new StatisticsScreen(_services, _book.Profile);
                default:
                    return null;
            }
        }

        /// <summary>Warum das Spiel von selbst anhielt: Gamepad weg oder Fenster ohne Fokus.</summary>
        public string ReasonFor(RawInput raw)
        {
            for (int i = 0; i < DeviceSeats.BrotherCount && raw.Focused; i++)
            {
                if (_services.Seats.LostThisFrame(i))
                {
                    return _services.Texts.Fill("menu.device_lost", "name", _services.Texts.Get(HudStyle.NameKey(i)));
                }
            }

            return _services.Texts.Get("menu.focus_lost");
        }
    }
}
