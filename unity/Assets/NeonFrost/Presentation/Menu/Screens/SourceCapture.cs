using System;
using System.Collections.Generic;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Wartet beim Umbelegen auf die nächste neue Taste eines Geräts. Erst muss alles losgelassen sein, damit die Taste, die
    /// das Warten auslöste, nicht selbst gemeint ist.
    /// </summary>
    public sealed class SourceCapture
    {
        private const float TriggerPressed = 0.5f;

        private static readonly IReadOnlyList<GameKey> AllKeys = (GameKey[])Enum.GetValues(typeof(GameKey));
        private static readonly IReadOnlyList<PadButtons> AllPadButtons = (PadButtons[])Enum.GetValues(typeof(PadButtons));

        private readonly DeviceKind _device;
        private readonly float _maxSeconds;
        private bool _wasReleased;
        private float _seconds;

        public SourceCapture(DeviceKind device, float maxSeconds)
        {
            _maxSeconds = maxSeconds;
            _device = device;
        }

        /// <summary>Wahr, sobald abgebrochen wurde: Esc, Start oder zu lange gewartet.</summary>
        public bool IsCancelled { get; private set; }

        /// <summary>Gefundene Taste; Kind None, solange noch gewartet wird.</summary>
        public InputSource Update(RawInput raw, float deltaSeconds)
        {
            _seconds += deltaSeconds;
            InputSource keyboard = Keyboard(raw);
            InputSource pad = Pad(raw);
            if (!_wasReleased)
            {
                _wasReleased = keyboard.Kind == SourceKind.None && pad.Kind == SourceKind.None;
                IsCancelled = _seconds >= _maxSeconds;
                return InputSource.None;
            }

            bool wantsOut = keyboard.Key == GameKey.Escape || pad.PadButton == PadButtons.Start;
            if (wantsOut || _seconds >= _maxSeconds)
            {
                IsCancelled = true;
                return InputSource.None;
            }

            return _device == DeviceKind.Gamepad ? pad : keyboard;
        }

        private static InputSource Keyboard(RawInput raw)
        {
            foreach (GameKey key in AllKeys)
            {
                if (key != GameKey.None && raw.Keys.Has(key))
                {
                    return InputSource.Of(key);
                }
            }

            MouseButtons mouse = raw.Mouse;
            return (mouse & MouseButtons.Left) != 0 ? InputSource.Of(MouseButtons.Left)
                : (mouse & MouseButtons.Right) != 0 ? InputSource.Of(MouseButtons.Right)
                : (mouse & MouseButtons.Middle) != 0 ? InputSource.Of(MouseButtons.Middle)
                : InputSource.None;
        }

        private static InputSource Pad(RawInput raw)
        {
            for (int slot = 0; slot < RawInput.MaxPads; slot++)
            {
                RawGamepad pad = raw.Pad(slot);
                if (!pad.Connected)
                {
                    continue;
                }

                if (pad.LeftTrigger > TriggerPressed || pad.RightTrigger > TriggerPressed)
                {
                    return InputSource.Of(pad.LeftTrigger > TriggerPressed ? PadButtons.LeftTrigger : PadButtons.RightTrigger);
                }

                foreach (PadButtons button in AllPadButtons)
                {
                    if (button != PadButtons.None && (pad.Buttons & button) != 0)
                    {
                        return InputSource.Of(button);
                    }
                }
            }

            return InputSource.None;
        }
    }
}
