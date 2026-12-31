using NeonFrost.Core.Api;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Input
{
    /// <summary>
    /// Macht aus RawInput, Belegung und Sitzplätzen je Bild die Eingabe jedes Bruders und die Menü-Eingaben.
    /// Kanten hängen am Gerät, nicht am Bruder: Ein Gerätewechsel löst nie eine gehaltene Taste neu aus.
    /// </summary>
    public sealed class InputMapper
    {
        private readonly InputOptions _options;
        private readonly KeyboardReader _keyboard = new KeyboardReader();
        private readonly EdgeTracker _keyboardEdges = new EdgeTracker();
        private readonly PadChannel[] _pads = new PadChannel[RawInput.MaxPads];
        private readonly BrotherInput[] _brothers = new BrotherInput[DeviceSeats.BrotherCount];
        private readonly MenuInput[] _brotherMenus = new MenuInput[DeviceSeats.BrotherCount];
        private MouseButtons _lastMouse;
        private Vec2 _lastPointer;
        private bool _hadPointer;
        private int _lastZoomKeys;

        public InputMapper(InputOptions options)
        {
            _options = options;
            for (int i = 0; i < _pads.Length; i++)
            {
                _pads[i] = new PadChannel();
            }
        }

        /// <summary>Menü-Eingaben von Tastatur und Maus, auch wenn sie keinem Bruder gehören.</summary>
        public MenuInput KeyboardMenu { get; private set; }

        /// <summary>Alle Geräte zusammen, für Menüs, die beide gemeinsam bedienen.</summary>
        public MenuInput SharedMenu { get; private set; }

        /// <summary>Zoomwunsch dieses Bildes: +1 näher, -1 weiter, 0 keiner.</summary>
        public int ZoomStep { get; private set; }

        /// <summary>Wahr, wenn ein Gamepad reihum zur nächsten Zoomstufe schalten will.</summary>
        public bool ZoomCycle { get; private set; }

        /// <summary>Wahr in dem Bild, in dem jemand zwischen Vollbild und Fenster wechseln will.</summary>
        public bool TogglesWindow => _keyboard.TogglesWindow;

        public BrotherInput Brother(int brother)
        {
            return _brothers[brother];
        }

        /// <summary>Menü-Eingaben nur vom Gerät dieses Bruders (Heldenwahl, Rast).</summary>
        public MenuInput MenuOf(int brother)
        {
            return _brotherMenus[brother];
        }

        /// <summary>Menü-Eingaben des Gamepads auf diesem RawInput-Platz (Beitreten, bevor es jemandem gehört).</summary>
        public MenuInput PadMenu(int slot)
        {
            return new MenuInput(_pads[slot].Edges.Menu);
        }

        public void Update(RawInput raw, DeviceSeats seats, Bindings bindings, float deltaSeconds)
        {
            DeviceSample keyboard = _keyboard.Read(raw, bindings);
            _keyboardEdges.Update(keyboard, _options, deltaSeconds);
            KeyboardMenu = ReadPointer(raw);
            UpdatePads(raw, bindings, deltaSeconds);
            UpdateZoomKeys();

            for (int i = 0; i < _brothers.Length; i++)
            {
                _brothers[i] = default;
                _brotherMenus[i] = default;
                int slot = seats.Device(i) == SeatDevice.Gamepad ? raw.FindPad(seats.PadId(i)) : -1;
                if (seats.Device(i) == SeatDevice.KeyboardMouse)
                {
                    _brothers[i] = Combine(keyboard, _keyboardEdges.Pressed);
                    _brotherMenus[i] = KeyboardMenu;
                }
                else if (slot >= 0)
                {
                    _brothers[i] = Combine(_pads[slot].Sample, _pads[slot].Edges.Pressed);
                    _brotherMenus[i] = PadMenu(slot);
                }
            }
        }

        private static BrotherInput Combine(in DeviceSample sample, Buttons pressed)
        {
            return new BrotherInput(sample.Move, sample.AimKind, sample.Aim, sample.Held, pressed, sample.ItemSteps);
        }

        private void UpdatePads(RawInput raw, Bindings bindings, float deltaSeconds)
        {
            ZoomCycle = false;
            MenuButtons all = MenuButtons.None;
            for (int slot = 0; slot < _pads.Length; slot++)
            {
                PadChannel channel = _pads[slot];
                channel.Update(raw.Pad(slot), bindings, _options, deltaSeconds);
                ZoomCycle |= channel.ZoomPressed;
                all |= channel.Edges.Menu;
            }

            SharedMenu = KeyboardMenu.With(all);
        }

        private MenuInput ReadPointer(RawInput raw)
        {
            bool moved = raw.Focused && _hadPointer && raw.MouseLogical != _lastPointer;
            bool clicked = (_keyboard.Mouse & ~_lastMouse & MouseButtons.Left) != 0;
            _lastMouse = _keyboard.Mouse;
            _lastPointer = raw.MouseLogical;
            _hadPointer = raw.Focused;
            return new MenuInput(_keyboardEdges.Menu, raw.MouseLogical, raw.Focused, moved, clicked);
        }

        private void UpdateZoomKeys()
        {
            bool closer = _keyboard.Holds(GameKey.Plus) || _keyboard.Holds(GameKey.NumpadPlus);
            bool wider = _keyboard.Holds(GameKey.Minus) || _keyboard.Holds(GameKey.NumpadMinus);
            int direction = (closer ? 1 : 0) - (wider ? 1 : 0);
            ZoomStep = direction != _lastZoomKeys ? direction : 0;
            _lastZoomKeys = direction;
        }

        /// <summary>Hält den Verlauf eines Gamepad-Platzes; wechselt dort das Gerät, beginnt er neu.</summary>
        private sealed class PadChannel
        {
            public readonly EdgeTracker Edges = new EdgeTracker();
            private readonly PadReader _reader = new PadReader();
            private bool _connected;
            private int _deviceId;
            private PadButtons _lastButtons;

            public DeviceSample Sample { get; private set; }
            public bool ZoomPressed { get; private set; }

            public void Update(in RawGamepad pad, Bindings bindings, InputOptions options, float deltaSeconds)
            {
                ZoomPressed = false;
                bool isNew = pad.Connected && (!_connected || _deviceId != pad.DeviceId);
                if (!pad.Connected || isNew)
                {
                    Edges.Reset();
                    _reader.Reset();
                    Sample = default;
                    _lastButtons = pad.Buttons;
                }

                _connected = pad.Connected;
                _deviceId = pad.DeviceId;
                if (!pad.Connected)
                {
                    return;
                }

                Sample = _reader.Read(pad, bindings, options);
                Edges.Update(Sample, options, deltaSeconds);
                ZoomPressed = (pad.Buttons & ~_lastButtons & PadButtons.RightStick) != 0;
                _lastButtons = pad.Buttons;
            }
        }
    }
}
