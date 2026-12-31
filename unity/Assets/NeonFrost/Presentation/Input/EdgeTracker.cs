using NeonFrost.Core.Api;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Macht aus gehaltenen Tasten eines Geräts Druckkanten und wiederholt gehaltene Menürichtungen.</summary>
    internal sealed class EdgeTracker
    {
        private const int DirectionCount = 4;

        private readonly float[] _repeatIn = new float[DirectionCount];
        private Buttons _lastHeld;
        private MenuButtons _lastMenu;
        private bool _primed;

        public Buttons Pressed { get; private set; }
        public MenuButtons Menu { get; private set; }

        /// <summary>Beginnt neu; was im nächsten Bild schon gehalten ist, gilt nicht als gedrückt.</summary>
        public void Reset()
        {
            _primed = false;
            Pressed = Buttons.None;
            Menu = MenuButtons.None;
        }

        public void Update(in DeviceSample sample, InputOptions options, float deltaSeconds)
        {
            if (!_primed)
            {
                _primed = true;
                _lastHeld = sample.Held;
                _lastMenu = sample.Menu;
                for (int i = 0; i < DirectionCount; i++)
                {
                    _repeatIn[i] = options.RepeatDelay;
                }
            }

            Pressed = sample.Held & ~_lastHeld;
            Menu = sample.Menu & ~_lastMenu;
            for (int i = 0; i < DirectionCount; i++)
            {
                var direction = (MenuButtons)(1 << i);
                if ((Menu & direction) != 0)
                {
                    _repeatIn[i] = options.RepeatDelay;
                }
                else if ((sample.Menu & direction) != 0)
                {
                    _repeatIn[i] -= deltaSeconds;
                    if (_repeatIn[i] <= 0f)
                    {
                        _repeatIn[i] = options.RepeatInterval;
                        Menu |= direction;
                    }
                }
            }

            _lastHeld = sample.Held;
            _lastMenu = sample.Menu;
        }
    }
}
