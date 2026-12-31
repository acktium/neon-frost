using NeonFrost.Core.Math;
using NeonFrost.Presentation.Feedback;
using NeonFrost.Presentation.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace NeonFrost.Host
{
    /// <summary>
    /// Füllt RawInput aus Tastatur, Maus und Gamepads und gibt die Vibration aus. Ohne Totzone, Belegung oder Sitzplatz:
    /// Das alles gehört zu Presentation.
    /// </summary>
    internal sealed class InputReader
    {
        private readonly RawInput _raw = new RawInput();
        private readonly KeyMap _keys = new KeyMap();
        private readonly RumbleTarget[] _rumble = new RumbleTarget[DeviceSeats.BrotherCount];
        private float _wheelRest;

        public RawInput Read(in ScreenFrame frame)
        {
            _raw.Clear();
            _raw.Focused = Application.isFocused;
            if (Keyboard.current != null)
            {
                _raw.Keys = _keys.Read(Keyboard.current);
            }

            if (Mouse.current != null)
            {
                ReadMouse(Mouse.current, frame);
            }

            int count = Mathf.Min(Gamepad.all.Count, RawInput.MaxPads);
            for (int i = 0; i < count; i++)
            {
                ReadPad(Gamepad.all[i], ref _raw.Pad(i));
            }

            return _raw;
        }

        /// <summary>Stellt die Motoren; nur bei einer Änderung geht etwas an das Gerät.</summary>
        public void Rumble(RumblePlan plan)
        {
            for (int i = 0; i < _rumble.Length; i++)
            {
                RumbleTarget old = _rumble[i];
                RumbleTarget wanted = plan.Of(i);
                _rumble[i] = wanted;
                bool isSamePad = old.HasPad && wanted.HasPad && old.PadId == wanted.PadId;
                if (old.HasPad && !isSamePad)
                {
                    SetMotors(old.PadId, 0f, 0f);
                }

                if (wanted.HasPad && !(isSamePad && old.Low == wanted.Low && old.High == wanted.High))
                {
                    SetMotors(wanted.PadId, wanted.Low, wanted.High);
                }
            }
        }

        public static void StopRumble() => InputSystem.ResetHaptics();

        public static bool EscapePressed() => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        // Ein gerade abgezogenes Gamepad gibt es nicht mehr; dann ist nichts zu tun.
        private static void SetMotors(int padId, float low, float high)
        {
            (InputSystem.GetDeviceById(padId) as Gamepad)?.SetMotorSpeeds(low, high);
        }

        private void ReadMouse(Mouse mouse, in ScreenFrame frame)
        {
            _raw.Mouse = (IsHeld(mouse.leftButton) ? MouseButtons.Left : MouseButtons.None)
                | (IsHeld(mouse.rightButton) ? MouseButtons.Right : MouseButtons.None)
                | (IsHeld(mouse.middleButton) ? MouseButtons.Middle : MouseButtons.None);
            Vector2 position = mouse.position.ReadValue();
            _raw.MouseScreen = new Vec2(position.x, Screen.height - position.y);
            _raw.MouseLogical = frame.ToLogical(_raw.MouseScreen);

            // Unity meldet 1 je Raste; feine Räder melden Bruchteile.
            _wheelRest += mouse.scroll.ReadValue().y;
            int notches = (int)_wheelRest;
            _wheelRest -= notches;
            _raw.Wheel = notches;
        }

        private static void ReadPad(Gamepad pad, ref RawGamepad raw)
        {
            raw.Connected = true;
            raw.DeviceId = pad.deviceId;

            // Unverarbeitet, weil Presentation die einzige Totzone hat; in Unity zeigt y nach oben.
            Vector2 left = pad.leftStick.ReadUnprocessedValue();
            Vector2 right = pad.rightStick.ReadUnprocessedValue();
            raw.LeftStick = new Vec2(left.x, -left.y);
            raw.RightStick = new Vec2(right.x, -right.y);
            raw.LeftTrigger = pad.leftTrigger.ReadValue();
            raw.RightTrigger = pad.rightTrigger.ReadValue();
            raw.Buttons = Held(pad.buttonSouth, PadButtons.A) | Held(pad.buttonEast, PadButtons.B)
                | Held(pad.buttonWest, PadButtons.X) | Held(pad.buttonNorth, PadButtons.Y)
                | Held(pad.leftShoulder, PadButtons.LeftShoulder) | Held(pad.rightShoulder, PadButtons.RightShoulder)
                | Held(pad.selectButton, PadButtons.Back) | Held(pad.startButton, PadButtons.Start)
                | Held(pad.leftStickButton, PadButtons.LeftStick) | Held(pad.rightStickButton, PadButtons.RightStick)
                | Held(pad.dpad.up, PadButtons.DpadUp) | Held(pad.dpad.down, PadButtons.DpadDown)
                | Held(pad.dpad.left, PadButtons.DpadLeft) | Held(pad.dpad.right, PadButtons.DpadRight);
        }

        private static PadButtons Held(ButtonControl control, PadButtons button) => IsHeld(control) ? button : PadButtons.None;

        // Auch ein Druck, der im selben Bild wieder endete, zählt.
        private static bool IsHeld(ButtonControl control) => control.isPressed || control.wasPressedThisFrame;
    }
}
