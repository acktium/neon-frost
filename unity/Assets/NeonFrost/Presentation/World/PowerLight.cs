using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Führt, wie viel Strom das Bild zeigt: 0, solange Aufträge offen sind, 1, sobald der Aufzug Strom hat. Der Wechsel ist
    /// weich; Umgebungslicht, Lampen, Fenster und Lichterketten richten sich danach.
    /// </summary>
    internal sealed class PowerLight
    {
        private readonly ScenePower _tuning;
        private bool _snaps = true;

        public PowerLight(ScenePower tuning)
        {
            _tuning = tuning;
        }

        /// <summary>0 dunkel, 1 alles hat Strom.</summary>
        public float Share { get; private set; }

        /// <summary>Wahr, sobald der Strom wieder da ist.</summary>
        public bool IsOn { get; private set; }

        public float AmbientFactor => MathUtil.Lerp(_tuning.DarkFactor, _tuning.LitFactor, Share);
        public float LampFactor => MathUtil.Lerp(_tuning.LampFactor, 1f, Share);
        public float TreeFactor => MathUtil.Lerp(_tuning.TreeFactor, 1f, Share);
        public float LampFlicker => IsOn ? 0f : _tuning.LampFlicker;

        /// <summary>Neue Ebene: Der erste Wert gilt sofort.</summary>
        public void Clear()
        {
            _snaps = true;
        }

        public void Update(FloorState floor, float deltaSeconds)
        {
            IsOn = floor.Elevator.IsOpen;
            float wanted = IsOn ? 1f : 0f;
            Share = _snaps ? wanted : MathUtil.Approach(Share, wanted, deltaSeconds / _tuning.BlendSeconds);
            _snaps = false;
        }
    }
}
