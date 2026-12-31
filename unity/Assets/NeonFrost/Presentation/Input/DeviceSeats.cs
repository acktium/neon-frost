using System;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Nennt, womit ein Bruder spielt.</summary>
    public enum SeatDevice
    {
        None,
        KeyboardMouse,
        Gamepad
    }

    /// <summary>
    /// Merkt sich, welcher Bruder (0 oder 1) welches Gerät hat. Ein Gerät gehört nie beiden.
    /// Ein abgezogenes Gamepad behält seinen Platz, bis es oder ein neu angestecktes zurückkommt.
    /// </summary>
    public sealed class DeviceSeats
    {
        public const int BrotherCount = 2;

        private readonly Seat[] _seats = new Seat[BrotherCount];
        private readonly int[] _knownPads = new int[RawInput.MaxPads];
        private int _knownCount;

        public SeatDevice Device(int brother)
        {
            return _seats[brother].Device;
        }

        /// <summary>Kennung des Gamepads; nur gültig, wenn Device Gamepad ist.</summary>
        public int PadId(int brother)
        {
            return _seats[brother].PadId;
        }

        /// <summary>Falsch, wenn der Bruder kein Gerät hat oder sein Gamepad gerade fehlt.</summary>
        public bool IsConnected(int brother)
        {
            return _seats[brother].Device != SeatDevice.None && !_seats[brother].Missing;
        }

        /// <summary>Wahr nur in dem Bild, in dem das Gamepad dieses Bruders verschwand (Anlass für eine Pause).</summary>
        public bool LostThisFrame(int brother)
        {
            return _seats[brother].LostNow;
        }

        /// <summary>Vorgabe: ein Bruder Tastatur und Maus, der andere das erste Gamepad, falls eines da ist.</summary>
        public void AssignDefaults(RawInput raw, int keyboardBrother)
        {
            int other = OtherOf(keyboardBrother);
            _seats[other] = default;
            AssignKeyboard(keyboardBrother);
            for (int i = 0; i < RawInput.MaxPads; i++)
            {
                if (raw.Pad(i).Connected)
                {
                    AssignPad(other, raw.Pad(i).DeviceId);
                    return;
                }
            }
        }

        /// <summary>Gibt Tastatur und Maus diesem Bruder; hatte sie der andere, tauschen beide.</summary>
        public void AssignKeyboard(int brother)
        {
            Assign(brother, new Seat { Device = SeatDevice.KeyboardMouse });
        }

        /// <summary>Gibt das Gamepad diesem Bruder; hatte es der andere, tauschen beide.</summary>
        public void AssignPad(int brother, int padId)
        {
            Assign(brother, new Seat { Device = SeatDevice.Gamepad, PadId = padId });
        }

        public void Release(int brother)
        {
            _seats[brother] = default;
        }

        /// <summary>Tauscht die Geräte beider Brüder.</summary>
        public void Swap()
        {
            Seat first = _seats[0];
            _seats[0] = _seats[1];
            _seats[1] = first;
        }

        /// <summary>Je Bild einmal vor dem InputMapper: erkennt Abziehen, Wiederanstecken und Ersatzgeräte.</summary>
        public void Update(RawInput raw)
        {
            for (int i = 0; i < BrotherCount; i++)
            {
                UpdatePresence(ref _seats[i], raw);
            }

            for (int slot = 0; slot < RawInput.MaxPads; slot++)
            {
                RawGamepad pad = raw.Pad(slot);
                if (pad.Connected && !WasKnown(pad.DeviceId) && !HasOwner(pad.DeviceId))
                {
                    GiveToMissingSeat(pad.DeviceId);
                }
            }

            RememberPads(raw);
        }

        private static int OtherOf(int brother)
        {
            return brother == 0 ? 1 : 0;
        }

        private static void UpdatePresence(ref Seat seat, RawInput raw)
        {
            seat.LostNow = false;
            if (seat.Device != SeatDevice.Gamepad)
            {
                return;
            }

            bool missing = raw.FindPad(seat.PadId) < 0;
            seat.LostNow = missing && !seat.Missing;
            seat.Missing = missing;
        }

        private void Assign(int brother, Seat seat)
        {
            ref Seat other = ref _seats[OtherOf(brother)];
            if (other.IsSameDevice(seat))
            {
                seat = other;
                other = _seats[brother];
            }

            _seats[brother] = seat;
        }

        private void GiveToMissingSeat(int padId)
        {
            for (int i = 0; i < BrotherCount; i++)
            {
                if (_seats[i].Missing)
                {
                    _seats[i] = new Seat { Device = SeatDevice.Gamepad, PadId = padId };
                    return;
                }
            }
        }

        private bool HasOwner(int padId)
        {
            var pad = new Seat { Device = SeatDevice.Gamepad, PadId = padId };
            return _seats[0].IsSameDevice(pad) || _seats[1].IsSameDevice(pad);
        }

        private bool WasKnown(int padId)
        {
            return Array.IndexOf(_knownPads, padId, 0, _knownCount) >= 0;
        }

        private void RememberPads(RawInput raw)
        {
            _knownCount = 0;
            for (int slot = 0; slot < RawInput.MaxPads; slot++)
            {
                if (raw.Pad(slot).Connected)
                {
                    _knownPads[_knownCount++] = raw.Pad(slot).DeviceId;
                }
            }
        }

        /// <summary>Hält Gerät und Anwesenheit eines Bruders.</summary>
        private struct Seat
        {
            public SeatDevice Device;
            public int PadId;
            public bool Missing;
            public bool LostNow;

            public bool IsSameDevice(Seat other)
            {
                return Device != SeatDevice.None && Device == other.Device
                    && (Device == SeatDevice.KeyboardMouse || PadId == other.PadId);
            }
        }
    }
}
