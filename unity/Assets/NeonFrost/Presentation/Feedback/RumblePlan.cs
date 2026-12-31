using System;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Feedback
{
    /// <summary>Sagt, wie stark ein Gamepad in diesem Bild vibrieren soll.</summary>
    public struct RumbleTarget
    {
        /// <summary>Falsch: Bruder hat kein Gamepad, der Host tut nichts.</summary>
        public bool HasPad;

        /// <summary>Kennung aus RawGamepad.DeviceId.</summary>
        public int PadId;

        /// <summary>Schwerer Motor 0 bis 1.</summary>
        public float Low;

        /// <summary>Leichter Motor 0 bis 1.</summary>
        public float High;
    }

    /// <summary>
    /// Trägt die Vibration beider Brüder für ein Bild. Die Werte gelten nur für dieses Bild; steht 0 darin, hält der Host
    /// den Motor an. Fehlt ein Update (Fokus weg, Pause), stellt er ebenfalls auf 0.
    /// </summary>
    public sealed class RumblePlan
    {
        private readonly RumbleTarget[] _targets = new RumbleTarget[DeviceSeats.BrotherCount];

        public RumbleTarget Of(int brother)
        {
            return _targets[brother];
        }

        public void Set(int brother, in RumbleTarget target)
        {
            _targets[brother] = target;
        }

        public void Clear()
        {
            Array.Clear(_targets, 0, _targets.Length);
        }
    }
}
