namespace NeonFrost.Presentation.Input
{
    /// <summary>Nennt die Vorgabe-Belegung, die festen Zweittasten und die Tasten, die niemand umbelegen darf.</summary>
    public static class DefaultBindings
    {
        public static InputSource Primary(DeviceKind device, GameAction action)
        {
            return device == DeviceKind.Gamepad ? InputSource.Of(PadPrimary(action)) : KeyboardPrimary(action);
        }

        public static InputSource Fixed(DeviceKind device, GameAction action)
        {
            if (device == DeviceKind.Gamepad)
            {
                return action == GameAction.Melee ? InputSource.Of(PadButtons.X) : InputSource.None;
            }

            switch (action)
            {
                case GameAction.Melee: return InputSource.Of(MouseButtons.Right);
                case GameAction.Ability: return InputSource.Of(GameKey.LeftShift);
                case GameAction.NextItem: return InputSource.Of(GameKey.C);
                case GameAction.Pause: return InputSource.Of(GameKey.Escape);
                default: return InputSource.None;
            }
        }

        /// <summary>Wahr, wenn die Quelle zum Gerät passt. Am Gamepad bleibt Laufen immer auf dem linken Stick.</summary>
        public static bool CanBind(DeviceKind device, GameAction action, InputSource source)
        {
            if (device == DeviceKind.Gamepad)
            {
                return source.Kind == SourceKind.Pad && action > GameAction.MoveRight;
            }

            return source.Kind == SourceKind.Key || source.Kind == SourceKind.Mouse;
        }

        /// <summary>Wahr, wenn die Taste auf diesem Gerät schon fest etwas anderes tut als diese Aktion.</summary>
        public static bool IsReserved(DeviceKind device, GameAction action, InputSource source)
        {
            for (int i = 0; i < Bindings.ActionCount; i++)
            {
                if ((GameAction)i != action && source.Kind != SourceKind.None && Fixed(device, (GameAction)i) == source)
                {
                    return true;
                }
            }

            if (device == DeviceKind.Gamepad)
            {
                // Start pausiert immer, der rechte Stick schaltet den Zoom.
                return (source.PadButton == PadButtons.Start && action != GameAction.Pause)
                    || source.PadButton == PadButtons.RightStick;
            }

            switch (source.Key)
            {
                case GameKey.Enter:
                case GameKey.NumpadEnter:
                case GameKey.Backspace:
                case GameKey.Plus:
                case GameKey.Minus:
                case GameKey.NumpadPlus:
                case GameKey.NumpadMinus:
                case GameKey.F3:
                case GameKey.F11:
                case GameKey.F12:
                    return true;
                default:
                    return false;
            }
        }

        private static InputSource KeyboardPrimary(GameAction action)
        {
            switch (action)
            {
                case GameAction.MoveUp: return InputSource.Of(GameKey.W);
                case GameAction.MoveDown: return InputSource.Of(GameKey.S);
                case GameAction.MoveLeft: return InputSource.Of(GameKey.A);
                case GameAction.MoveRight: return InputSource.Of(GameKey.D);
                case GameAction.Fire: return InputSource.Of(MouseButtons.Left);
                case GameAction.Melee: return InputSource.Of(GameKey.V);
                case GameAction.Dodge: return InputSource.Of(GameKey.Space);
                case GameAction.Interact: return InputSource.Of(GameKey.E);
                case GameAction.Ability: return InputSource.Of(GameKey.F);
                case GameAction.SwitchGun: return InputSource.Of(GameKey.Q);
                case GameAction.UseItem: return InputSource.Of(GameKey.R);
                case GameAction.NextItem: return InputSource.Of(GameKey.Tab);
                case GameAction.Sneak: return InputSource.Of(GameKey.LeftCtrl);
                case GameAction.Distract: return InputSource.Of(GameKey.G);
                case GameAction.Reload: return InputSource.Of(GameKey.T);
                case GameAction.NextHack: return InputSource.Of(GameKey.X);
                case GameAction.Pause: return InputSource.Of(GameKey.Escape);
                default: return InputSource.None; // PrevItem liegt nur auf dem Mausrad.
            }
        }

        private static PadButtons PadPrimary(GameAction action)
        {
            switch (action)
            {
                case GameAction.Fire: return PadButtons.RightTrigger;
                case GameAction.Melee: return PadButtons.RightShoulder;
                case GameAction.Dodge: return PadButtons.B;
                case GameAction.Interact: return PadButtons.A;
                case GameAction.Ability: return PadButtons.LeftTrigger;
                case GameAction.SwitchGun: return PadButtons.Y;
                case GameAction.UseItem: return PadButtons.LeftShoulder;
                case GameAction.NextItem: return PadButtons.DpadRight;
                case GameAction.PrevItem: return PadButtons.DpadLeft;
                case GameAction.Distract: return PadButtons.LeftStick;
                case GameAction.Reload: return PadButtons.DpadDown;
                case GameAction.NextHack: return PadButtons.DpadUp;
                case GameAction.Pause: return PadButtons.Start;
                default: return PadButtons.None; // Laufen und Schleichen liegen auf dem linken Stick.
            }
        }
    }
}
