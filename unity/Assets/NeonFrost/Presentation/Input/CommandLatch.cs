using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Input
{
    /// <summary>
    /// Sammelt die Druckkanten eines Bruders über mehrere Bilder und gibt sie an genau einen Simulationsschritt.
    /// Je Bruder eine Instanz: in jedem Bild Collect, je Schritt einmal Take.
    /// </summary>
    public sealed class CommandLatch
    {
        private const int MaxWaitingItemSteps = 3;

        private Vec2 _move;
        private Vec2 _aim;
        private bool _aimIsPoint;
        private Buttons _held;
        private Buttons _pressed;
        private int _itemSteps;

        /// <summary>Nimmt die Eingabe eines Bildes auf; view ist die Ansicht dieses Bruders aus dem zuletzt gezeigten Bild.</summary>
        public void Collect(in BrotherInput input, ViewPlan view)
        {
            _move = input.Move;
            _aimIsPoint = input.AimKind == AimKind.ScreenPoint;
            _aim = _aimIsPoint ? ScreenToWorld.Convert(view, input.Aim) : input.Aim;
            _held = input.Held;
            _pressed |= input.Pressed;
            _itemSteps = MathUtil.Clamp(_itemSteps + input.ItemSteps, -MaxWaitingItemSteps, MaxWaitingItemSteps);
        }

        /// <summary>
        /// Befehl für den nächsten Schritt. Druckkanten sind danach verbraucht, Gehaltenes bleibt.
        /// Vom Mausrad geht je Schritt eine Raste ab.
        /// </summary>
        public PlayerCommand Take()
        {
            Buttons pressed = _pressed;
            _pressed = Buttons.None;
            if (_itemSteps > 0)
            {
                pressed |= Buttons.NextItem;
                _itemSteps--;
            }
            else if (_itemSteps < 0)
            {
                pressed |= Buttons.PrevItem;
                _itemSteps++;
            }

            return new PlayerCommand(_move, _aim, _aimIsPoint, _held, pressed);
        }

        /// <summary>Vergisst alles, etwa beim Öffnen der Pause oder beim Ebenenwechsel.</summary>
        public void Clear()
        {
            _move = Vec2.Zero;
            _aim = Vec2.Zero;
            _aimIsPoint = false;
            _held = Buttons.None;
            _pressed = Buttons.None;
            _itemSteps = 0;
        }
    }
}
