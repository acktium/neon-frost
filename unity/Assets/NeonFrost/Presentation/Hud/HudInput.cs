using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Trägt, was das HUD in einem Bild wissen muss.</summary>
    public struct HudInput
    {
        /// <summary>Laufende Partie mit Ebene.</summary>
        public GameSession Session;

        public FramePlan Plan;
        public DeviceSeats Seats;

        /// <summary>Was seit dem letzten Bild geschah; gilt nur in diesem Bild.</summary>
        public IReadOnlyList<SimEvent> Events;

        public Vec2 Pointer;
        public bool HasPointer;

        /// <summary>Wahr in dem Bild, in dem jemand den Zoom verstellt.</summary>
        public bool ZoomChanged;

        /// <summary>Bruder (0 oder 1), der ohne Teilung links sitzt.</summary>
        public int LeftBrother;

        /// <summary>Vergangene Zeit; 0 in der Pause.</summary>
        public float DeltaSeconds;

        public FloorState Floor => Session.Floor;

        /// <summary>Tastatur oder Gamepad, je nachdem, womit dieser Bruder gerade spielt.</summary>
        public DeviceKind KindOf(int brother)
        {
            return Seats.Device(brother) == SeatDevice.Gamepad ? DeviceKind.Gamepad : DeviceKind.KeyboardMouse;
        }
    }
}
