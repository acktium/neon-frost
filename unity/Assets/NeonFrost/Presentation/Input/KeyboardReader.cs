using NeonFrost.Core.Api;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Input
{
    /// <summary>
    /// Übersetzt Tastatur und Maus in Aktionen. Ohne Fokus meldet er nichts; was bei der Rückkehr des Fokus noch
    /// gehalten ist, zählt erst nach dem Loslassen wieder.
    /// </summary>
    internal sealed class KeyboardReader
    {
        private const int MaxWheelSteps = 3;

        private bool _hadFocus = true;
        private KeySet _blockedKeys;
        private MouseButtons _blockedMouse;
        private KeySet _keys;
        private MouseButtons _mouse;

        public MouseButtons Mouse => _mouse;

        /// <summary>Wahr in dem Bild, in dem F11 oder Alt+Enter gedrückt wurde.</summary>
        public bool TogglesWindow { get; private set; }

        public DeviceSample Read(RawInput raw, Bindings bindings)
        {
            Filter(raw);
            ReadToggle();
            var sample = new DeviceSample();
            if (!raw.Focused)
            {
                return sample;
            }

            float x = Axis(bindings, GameAction.MoveLeft, GameAction.MoveRight);
            float y = Axis(bindings, GameAction.MoveUp, GameAction.MoveDown);
            sample.Move = new Vec2(x, y).ClampLength(1f);
            sample.AimKind = AimKind.ScreenPoint;
            sample.Aim = raw.MouseLogical;
            sample.ItemSteps = MathUtil.Clamp(-raw.Wheel, -MaxWheelSteps, MaxWheelSteps);
            for (GameAction action = GameAction.Fire; action < GameAction.Pause; action++)
            {
                if (IsHeld(bindings, action))
                {
                    sample.Held |= ActionButtons.Of(action);
                }
            }

            sample.Menu = ReadMenu(bindings);
            return sample;
        }

        public bool Holds(GameKey key)
        {
            return _keys.Has(key);
        }

        private void Filter(RawInput raw)
        {
            if (!raw.Focused)
            {
                _hadFocus = false;
                _keys = default;
                _mouse = MouseButtons.None;
                return;
            }

            if (!_hadFocus)
            {
                _blockedKeys = raw.Keys;
                _blockedMouse = raw.Mouse;
                _hadFocus = true;
            }

            _blockedKeys = _blockedKeys.And(raw.Keys);
            _blockedMouse &= raw.Mouse;
            _keys = raw.Keys.Without(_blockedKeys);
            _mouse = raw.Mouse & ~_blockedMouse;
        }

        // Die Taste gilt danach erst nach dem Loslassen wieder: So bestätigt das Enter aus Alt+Enter nie nebenbei ein Menü.
        private void ReadToggle()
        {
            bool withAlt = _keys.Has(GameKey.LeftAlt) || _keys.Has(GameKey.RightAlt);
            TogglesWindow = _keys.Has(GameKey.F11) || (withAlt && _keys.Has(GameKey.Enter));
            if (TogglesWindow)
            {
                _blockedKeys.Set(GameKey.F11, true);
                _blockedKeys.Set(GameKey.Enter, true);
                _keys = _keys.Without(_blockedKeys);
            }
        }

        // Pfeile, Enter, Leertaste, Esc und Rücktaste bedienen Menüs immer, egal was umbelegt ist.
        private MenuButtons ReadMenu(Bindings bindings)
        {
            MenuButtons menu = MenuButtons.None;
            menu |= If(_keys.Has(GameKey.Up) || IsHeld(bindings, GameAction.MoveUp), MenuButtons.Up);
            menu |= If(_keys.Has(GameKey.Down) || IsHeld(bindings, GameAction.MoveDown), MenuButtons.Down);
            menu |= If(_keys.Has(GameKey.Left) || IsHeld(bindings, GameAction.MoveLeft), MenuButtons.Left);
            menu |= If(_keys.Has(GameKey.Right) || IsHeld(bindings, GameAction.MoveRight), MenuButtons.Right);
            menu |= If(
                _keys.Has(GameKey.Enter) || _keys.Has(GameKey.NumpadEnter) || _keys.Has(GameKey.Space)
                    || IsHeld(bindings, GameAction.Interact),
                MenuButtons.Confirm);
            menu |= If(_keys.Has(GameKey.Escape) || _keys.Has(GameKey.Backspace), MenuButtons.Back);
            menu |= If(IsHeld(bindings, GameAction.Pause), MenuButtons.Pause);
            return menu;
        }

        private float Axis(Bindings bindings, GameAction negative, GameAction positive)
        {
            return (IsHeld(bindings, positive) ? 1f : 0f) - (IsHeld(bindings, negative) ? 1f : 0f);
        }

        private bool IsHeld(Bindings bindings, GameAction action)
        {
            return IsHeld(bindings.Primary(DeviceKind.KeyboardMouse, action))
                || IsHeld(bindings.Fixed(DeviceKind.KeyboardMouse, action));
        }

        private bool IsHeld(InputSource source)
        {
            return _keys.Has(source.Key) || (_mouse & source.MouseButton) != 0;
        }

        private static MenuButtons If(bool held, MenuButtons button)
        {
            return held ? button : MenuButtons.None;
        }
    }
}
