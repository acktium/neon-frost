using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Hält den rohen Zustand eines Gamepads in einem Bild; Sticks reichen von -1 bis 1, y wächst nach unten.</summary>
    public struct RawGamepad
    {
        public bool Connected;

        /// <summary>Bleibt gleich, solange das Gerät angeschlossen ist; möglichst auch nach dem Wiederanstecken.</summary>
        public int DeviceId;

        public Vec2 LeftStick;
        public Vec2 RightStick;
        public float LeftTrigger;
        public float RightTrigger;

        /// <summary>Ohne LeftTrigger und RightTrigger; die leitet der InputMapper aus der Schwelle ab.</summary>
        public PadButtons Buttons;
    }

    /// <summary>
    /// Trägt den Zustand aller Eingabegeräte eines Bildes. Unity füllt ihn, sonst nichts:
    /// Belegung, Totzonen, Kanten und Sitzplätze entstehen erst danach.
    /// </summary>
    public sealed class RawInput
    {
        public const int MaxPads = 4;

        private readonly RawGamepad[] _pads = new RawGamepad[MaxPads];

        /// <summary>Feld, weil es per Set veränderbar bleiben muss: raw.Keys.Set(...).</summary>
        public KeySet Keys;

        public MouseButtons Mouse { get; set; }

        /// <summary>Mausposition in Pixeln des Fensters, y nach unten.</summary>
        public Vec2 MouseScreen { get; set; }

        /// <summary>Mausposition im logischen Bild 1280 x 720, y nach unten.</summary>
        public Vec2 MouseLogical { get; set; }

        /// <summary>Rasten des Mausrads in diesem Bild; positiv ist vom Körper weg (hoch).</summary>
        public int Wheel { get; set; }

        /// <summary>Falsch, solange das Fenster nicht im Vordergrund ist.</summary>
        public bool Focused { get; set; } = true;

        /// <summary>Platz 0 bis 3 als Verweis, damit der Host ihn direkt füllen kann.</summary>
        public ref RawGamepad Pad(int index)
        {
            return ref _pads[index];
        }

        /// <summary>Platz des angeschlossenen Gamepads mit dieser Kennung oder -1.</summary>
        public int FindPad(int deviceId)
        {
            for (int i = 0; i < _pads.Length; i++)
            {
                if (_pads[i].Connected && _pads[i].DeviceId == deviceId)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>Vor jedem Füllen aufrufen: nichts gehalten, kein Gamepad, Fenster im Vordergrund.</summary>
        public void Clear()
        {
            Keys = default;
            Mouse = MouseButtons.None;
            MouseScreen = Vec2.Zero;
            MouseLogical = Vec2.Zero;
            Wheel = 0;
            Focused = true;
            Array.Clear(_pads, 0, _pads.Length);
        }
    }
}
