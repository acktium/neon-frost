using NeonFrost.Core.Api;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Übersetzt ein Gamepad in Aktionen: Totzonen, Trigger als Tasten, Schleichen mit halbem Stick.</summary>
    internal sealed class PadReader
    {
        private const float MinDeadZone = 0.05f;
        private const float MaxDeadZone = 0.6f;

        private bool _sneaking;

        public void Reset()
        {
            _sneaking = false;
        }

        public DeviceSample Read(in RawGamepad pad, Bindings bindings, InputOptions options)
        {
            float deadZone = MathUtil.Clamp(options.DeadZone, MinDeadZone, MaxDeadZone);
            PadButtons held = ButtonsOf(pad, options);
            var sample = new DeviceSample();
            for (GameAction action = GameAction.Fire; action < GameAction.Pause; action++)
            {
                if (IsHeld(held, bindings, action))
                {
                    sample.Held |= ActionButtons.Of(action);
                }
            }

            ReadMove(pad.LeftStick, deadZone, options, ref sample);
            if (pad.RightStick.Length > deadZone + options.AimExtra)
            {
                sample.AimKind = AimKind.Direction;
                sample.Aim = pad.RightStick.Normalized;
            }

            sample.Menu = ReadMenu(pad.LeftStick, held, bindings, options);
            return sample;
        }

        /// <summary>Tasten samt Triggern, die ihre Schwelle überschreiten.</summary>
        public static PadButtons ButtonsOf(in RawGamepad pad, InputOptions options)
        {
            PadButtons held = pad.Buttons & ~(PadButtons.LeftTrigger | PadButtons.RightTrigger);
            held |= pad.LeftTrigger > options.TriggerThreshold ? PadButtons.LeftTrigger : PadButtons.None;
            held |= pad.RightTrigger > options.TriggerThreshold ? PadButtons.RightTrigger : PadButtons.None;
            return held;
        }

        private void ReadMove(Vec2 stick, float deadZone, InputOptions options, ref DeviceSample sample)
        {
            float length = stick.Length;
            _sneaking = length > deadZone && length <= (_sneaking ? options.SneakUntil : options.SneakBelow);
            if (length <= deadZone)
            {
                return;
            }

            if (_sneaking)
            {
                // Volle Länge: Das Schleichtempo bestimmt allein der Kern, sonst würde doppelt gebremst.
                sample.Held |= Buttons.Sneak;
                sample.Move = stick.Normalized;
                return;
            }

            float strength = (length - deadZone) / (1f - options.OuterMargin - deadZone);
            sample.Move = stick.Normalized * MathUtil.Clamp01(strength);
        }

        private static MenuButtons ReadMenu(Vec2 stick, PadButtons held, Bindings bindings, InputOptions options)
        {
            MenuButtons menu = MenuButtons.None;
            menu |= If(Has(held, PadButtons.DpadUp) || stick.Y < -options.MenuStick, MenuButtons.Up);
            menu |= If(Has(held, PadButtons.DpadDown) || stick.Y > options.MenuStick, MenuButtons.Down);
            menu |= If(Has(held, PadButtons.DpadLeft) || stick.X < -options.MenuStick, MenuButtons.Left);
            menu |= If(Has(held, PadButtons.DpadRight) || stick.X > options.MenuStick, MenuButtons.Right);
            menu |= If(Has(held, PadButtons.A), MenuButtons.Confirm);
            menu |= If(Has(held, PadButtons.B), MenuButtons.Back);
            menu |= If(IsHeld(held, bindings, GameAction.Pause), MenuButtons.Pause);
            return menu;
        }

        private static bool IsHeld(PadButtons held, Bindings bindings, GameAction action)
        {
            return Has(held, bindings.Primary(DeviceKind.Gamepad, action).PadButton)
                || Has(held, bindings.Fixed(DeviceKind.Gamepad, action).PadButton);
        }

        private static bool Has(PadButtons held, PadButtons button)
        {
            return (held & button) != 0;
        }

        private static MenuButtons If(bool held, MenuButtons button)
        {
            return held ? button : MenuButtons.None;
        }
    }
}
