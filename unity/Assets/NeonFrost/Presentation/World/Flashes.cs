using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Beschreibt etwas Kurzes: einen wachsenden Ring, ein aufblitzendes Licht oder einen Strahl.</summary>
    internal struct Flash
    {
        public Vec2 From;

        /// <summary>Nur Strahl: Ende.</summary>
        public Vec2 To;

        /// <summary>Ring: Endradius; Licht: Reichweite; Strahl: Breite.</summary>
        public float Size;

        public float Intensity;
        public Rgba Color;
        public float Age;
        public float Life;

        /// <summary>1 am Anfang, 0 am Ende.</summary>
        public float Left => MathUtil.Clamp01(1f - Age / Life);
    }

    /// <summary>Hält einen kleinen festen Vorrat kurzer Erscheinungen; ist er voll, weicht die älteste.</summary>
    internal sealed class FlashList
    {
        private readonly Flash[] _all;

        public FlashList(int capacity)
        {
            _all = new Flash[capacity];
        }

        public int Count { get; private set; }

        public ref Flash this[int index] => ref _all[index];

        public void Clear()
        {
            Count = 0;
        }

        public void Add(in Flash flash)
        {
            if (Count == _all.Length)
            {
                Array.Copy(_all, 1, _all, 0, _all.Length - 1);
                Count--;
            }

            _all[Count] = flash;
            Count++;
        }

        public void Update(float deltaSeconds)
        {
            int kept = 0;
            for (int i = 0; i < Count; i++)
            {
                Flash flash = _all[i];
                flash.Age += deltaSeconds;
                if (flash.Age < flash.Life)
                {
                    _all[kept] = flash;
                    kept++;
                }
            }

            Count = kept;
        }
    }
}
