using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft Totzone, Bewegung, Sitzplätze, Druckkanten, Fokus und Menü-Wiederholung der Eingabe.</summary>
    public sealed class InputMapperTests
    {
        private const float Dt = 1f / 60f;
        private const int Kai = 0;
        private const int Milo = 1;
        private const int PadA = 71;
        private const int PadB = 72;

        private RawInput _raw;
        private DeviceSeats _seats;
        private Bindings _bindings;
        private InputMapper _mapper;

        [SetUp]
        public void SetUp()
        {
            _raw = new RawInput();
            _seats = new DeviceSeats();
            _bindings = new Bindings();
            _mapper = new InputMapper(new InputOptions());
            Connect(0, PadA);
            _seats.AssignDefaults(_raw, Kai);
            Frame();
        }

        [Test]
        public void KeyboardDiagonalHasLengthOne()
        {
            Hold(GameKey.W, GameKey.D);
            Vec2 move = _mapper.Brother(Kai).Move;
            Assert.That(move.Length, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(move.X, Is.GreaterThan(0f));
            Assert.That(move.Y, Is.LessThan(0f), "y wächst nach unten");
            Assert.That(_mapper.Brother(Milo).Move, Is.EqualTo(Vec2.Zero));
        }

        [TestCase(0.21f, 0f)]
        [TestCase(0.80f, 0.7945f)]
        [TestCase(0.95f, 1f)]
        [TestCase(1f, 1f)]
        public void StickDeadZoneAndOuterMargin(float deflection, float expected)
        {
            _raw.Pad(0).LeftStick = Vec2.FromAngle(0.7f, deflection);
            Frame();
            Vec2 move = _mapper.Brother(Milo).Move;
            Assert.That(move.Length, Is.EqualTo(expected).Within(0.001f));
            Assert.That(expected == 0f || MathF.Abs(move.Angle - 0.7f) < 0.001f, Is.True, "Richtung verändert");
        }

        [Test]
        public void HalfStickSneaksWithHysteresis()
        {
            Assert.That(SneaksAt(0.65f), Is.False);
            Assert.That(SneaksAt(0.60f), Is.True);
            Assert.That(_mapper.Brother(Milo).Move.Length, Is.EqualTo(1f).Within(0.0001f), "das Schleichtempo macht der Kern");
            Assert.That(SneaksAt(0.70f), Is.True);
            Assert.That(SneaksAt(0.73f), Is.False);
            Assert.That(SneaksAt(0.70f), Is.False);
        }

        [Test]
        public void AimIsPointForMouseAndDirectionForStick()
        {
            _raw.MouseLogical = new Vec2(900f, 100f);
            _raw.Pad(0).RightStick = new Vec2(0f, -0.34f);
            Frame();
            Assert.That(_mapper.Brother(Kai).AimKind, Is.EqualTo(AimKind.ScreenPoint));
            Assert.That(_mapper.Brother(Kai).Aim, Is.EqualTo(new Vec2(900f, 100f)));
            Assert.That(_mapper.Brother(Milo).AimKind, Is.EqualTo(AimKind.None));
            _raw.Pad(0).RightStick = new Vec2(0f, -0.4f);
            Frame();
            Assert.That(_mapper.Brother(Milo).AimKind, Is.EqualTo(AimKind.Direction));
            Assert.That(_mapper.Brother(Milo).Aim, Is.EqualTo(new Vec2(0f, -1f)));
        }

        [Test]
        public void PressedLastsOneFrameHeldStays()
        {
            _raw.Pad(0).RightTrigger = 0.5f;
            Frame();
            Assert.That(_mapper.Brother(Milo).Pressed, Is.EqualTo(Buttons.Fire));
            Frame();
            Assert.That(_mapper.Brother(Milo).Pressed, Is.EqualTo(Buttons.None));
            Assert.That(_mapper.Brother(Milo).Held, Is.EqualTo(Buttons.Fire));
            Assert.That(_mapper.Brother(Kai).Held, Is.EqualTo(Buttons.None));
        }

        [Test]
        public void TwoPadsServeBothBrothers()
        {
            Connect(1, PadB);
            _seats.AssignPad(Kai, PadB);
            Frame();
            _raw.Pad(0).Buttons = PadButtons.A;
            _raw.Pad(1).Buttons = PadButtons.B;
            Frame();
            Assert.That(_mapper.Brother(Milo).Pressed, Is.EqualTo(Buttons.Interact));
            Assert.That(_mapper.Brother(Kai).Pressed, Is.EqualTo(Buttons.Dodge));
            Hold(GameKey.Space);
            Assert.That(_mapper.Brother(Kai).Held, Is.EqualTo(Buttons.Dodge), "nur das Gamepad zählt");
            Assert.That(_mapper.KeyboardMenu.Has(MenuButtons.Confirm), Is.True, "die Tastatur bedient Menüs immer");
        }

        [Test]
        public void SwappingDevicesNeverRetriggersHeldButtons()
        {
            Hold(GameKey.Space);
            _raw.Pad(0).Buttons = PadButtons.A;
            Frame();
            _seats.Swap();
            Frame();
            Assert.That(_mapper.Brother(Milo).Held, Is.EqualTo(Buttons.Dodge));
            Assert.That(_mapper.Brother(Kai).Held, Is.EqualTo(Buttons.Interact));
            Assert.That(_mapper.Brother(Kai).Pressed | _mapper.Brother(Milo).Pressed, Is.EqualTo(Buttons.None));
        }

        [Test]
        public void AssigningTakenDeviceSwapsSeats()
        {
            _seats.AssignKeyboard(Milo);
            Assert.That(_seats.Device(Milo), Is.EqualTo(SeatDevice.KeyboardMouse));
            Assert.That(_seats.Device(Kai), Is.EqualTo(SeatDevice.Gamepad));
            Assert.That(_seats.PadId(Kai), Is.EqualTo(PadA));
        }

        [Test]
        public void LostPadIsReportedOnceAndNewPadTakesTheSeat()
        {
            _raw.Pad(0).Buttons = PadButtons.A;
            Frame();
            _raw.Pad(0) = default;
            Frame();
            Assert.That(_seats.LostThisFrame(Milo), Is.True);
            Assert.That(_seats.IsConnected(Milo), Is.False);
            Assert.That(_mapper.Brother(Milo).Held, Is.EqualTo(Buttons.None));
            Frame();
            Assert.That(_seats.LostThisFrame(Milo), Is.False);

            Connect(2, PadB);
            _raw.Pad(2).Buttons = PadButtons.A;
            Frame();
            Assert.That(_seats.IsConnected(Milo), Is.True);
            Assert.That(_seats.PadId(Milo), Is.EqualTo(PadB));
            Assert.That(_mapper.Brother(Milo).Pressed, Is.EqualTo(Buttons.None), "schon gehalten beim Anstecken");
        }

        [Test]
        public void SparePadThatWasAlreadyThereDoesNotTakeTheSeat()
        {
            Connect(1, PadB);
            Frame();
            _raw.Pad(0) = default;
            Frame();
            Assert.That(_seats.IsConnected(Milo), Is.False);
            Connect(0, PadA);
            Frame();
            Assert.That(_seats.PadId(Milo), Is.EqualTo(PadA));
            Assert.That(_seats.IsConnected(Milo), Is.True);
        }

        [Test]
        public void KeyHeldAcrossFocusChangeDoesNotTriggerUntilReleased()
        {
            Hold(GameKey.Space);
            _raw.Focused = false;
            Frame();
            Assert.That(_mapper.Brother(Kai).Held, Is.EqualTo(Buttons.None));
            _raw.Focused = true;
            _raw.Mouse = MouseButtons.Left;
            Frame();
            Assert.That(_mapper.Brother(Kai).Held | _mapper.Brother(Kai).Pressed, Is.EqualTo(Buttons.None));
            Assert.That(_mapper.KeyboardMenu.PointerClicked, Is.False);
            _raw.Mouse = MouseButtons.None;
            Release(GameKey.Space);
            Hold(GameKey.Space);
            Assert.That(_mapper.Brother(Kai).Pressed, Is.EqualTo(Buttons.Dodge));
        }

        [Test]
        public void MenuDirectionRepeatsAfterDelay()
        {
            _raw.Pad(0).LeftStick = new Vec2(0f, 0.7f);
            int pulses = 0;
            for (int i = 0; i < 60; i++)
            {
                Frame();
                pulses += _mapper.MenuOf(Milo).Has(MenuButtons.Down) ? 1 : 0;
                if (i == 19)
                {
                    Assert.That(pulses, Is.EqualTo(1), "vor 0,35 s keine Wiederholung");
                }
            }

            // Sofort, bei 0,35 s, danach alle 0,13 s: in einer Sekunde 1 + 1 + 4 oder 5.
            Assert.That(pulses, Is.InRange(6, 7));
            Assert.That(_mapper.MenuOf(Kai).Has(MenuButtons.Down), Is.False);
        }

        [Test]
        public void SharedMenuHearsEveryDevice()
        {
            _raw.Pad(0).Buttons = PadButtons.Start;
            Hold(GameKey.Enter);
            Assert.That(_mapper.SharedMenu.Has(MenuButtons.Pause), Is.True);
            Assert.That(_mapper.SharedMenu.Has(MenuButtons.Confirm), Is.True);
        }

        [Test]
        public void ZoomKeysFireOncePerPress()
        {
            Hold(GameKey.Plus);
            Assert.That(_mapper.ZoomStep, Is.EqualTo(1));
            Frame();
            Assert.That(_mapper.ZoomStep, Is.EqualTo(0));
            _raw.Pad(0).Buttons = PadButtons.RightStick;
            Frame();
            Assert.That(_mapper.ZoomCycle, Is.True);
            Frame();
            Assert.That(_mapper.ZoomCycle, Is.False);
        }

        [Test]
        public void ReboundKeyWorks()
        {
            _bindings.Rebind(DeviceKind.KeyboardMouse, GameAction.Dodge, InputSource.Of(GameKey.B));
            Hold(GameKey.B);
            Assert.That(_mapper.Brother(Kai).Pressed, Is.EqualTo(Buttons.Dodge));
        }

        private bool SneaksAt(float deflection)
        {
            _raw.Pad(0).LeftStick = new Vec2(deflection, 0f);
            Frame();
            return (_mapper.Brother(Milo).Held & Buttons.Sneak) != 0;
        }

        private void Connect(int slot, int deviceId)
        {
            _raw.Pad(slot) = new RawGamepad { Connected = true, DeviceId = deviceId };
        }

        private void Hold(params GameKey[] keys)
        {
            foreach (GameKey key in keys)
            {
                _raw.Keys.Set(key, true);
            }

            Frame();
        }

        private void Release(GameKey key)
        {
            _raw.Keys.Set(key, false);
            Frame();
        }

        private void Frame()
        {
            _seats.Update(_raw);
            _mapper.Update(_raw, _seats, _bindings, Dt);
        }
    }
}
