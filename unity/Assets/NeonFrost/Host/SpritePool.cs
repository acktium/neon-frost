using System;
using System.Collections.Generic;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Host
{
    /// <summary>
    /// Zeichnet die Bilder einer Ansicht. Ebene, dann Sortier-y, dann Platz in der Liste ergeben die Zeichenreihenfolge; sie
    /// wird dicht durchgezählt, weil Unity nur 16 Bit dafür hat. Boden und Übriges haben je einen eigenen Vorrat: So bleiben
    /// die Bodenkacheln unberührt, solange die Kamera nicht über eine Kachelgrenze läuft.
    /// </summary>
    internal sealed class SpritePool
    {
        private const int FloorOrder = -30000;
        private const int MaxSprites = -FloorOrder / SpriteSlot.OrdersPerSprite;

        // Schlüssel: 4 Bit Ebene, 40 Bit Sortier-y in 1/16 Pixel, 20 Bit Platz in der Liste.
        private const int IndexBits = 20;
        private const int LayerShift = 60;
        private const double SortSteps = 16.0;
        private const double SortOffset = 1048576.0;

        private readonly List<SpriteSlot> _slots = new List<SpriteSlot>();
        private readonly Func<SpriteSlot> _create;
        private readonly int _view;
        private readonly bool _isFloor;
        private ulong[] _keys = new ulong[1024];

        /// <param name="isFloor">Wahr: nur die Ebene Floor; falsch: alles andere.</param>
        public SpritePool(int view, bool isFloor, Func<SpriteSlot> create)
        {
            _view = view;
            _isFloor = isFloor;
            _create = create;
        }

        public void Show(List<SpriteDraw> draws)
        {
            int count = Sort(draws);
            if (count > MaxSprites)
            {
                throw new InvalidOperationException("Zu viele Bilder in einer Ansicht: " + count + ", möglich sind " + MaxSprites + ".");
            }

            int first = _isFloor ? FloorOrder : 0;
            for (int i = 0; i < count; i++)
            {
                if (i == _slots.Count)
                {
                    _slots.Add(_create());
                }

                int index = (int)(_keys[i] & ((1UL << IndexBits) - 1UL));
                _slots[i].Show(draws[index], _view, first + i * SpriteSlot.OrdersPerSprite);
            }

            for (int i = count; i < _slots.Count; i++)
            {
                _slots[i].Hide();
            }
        }

        private int Sort(List<SpriteDraw> draws)
        {
            if (_keys.Length < draws.Count)
            {
                _keys = new ulong[draws.Count * 2];
            }

            int count = 0;
            for (int i = 0; i < draws.Count; i++)
            {
                SpriteDraw draw = draws[i];
                if ((draw.Layer == SpriteLayer.Floor) == _isFloor)
                {
                    ulong depth = draw.Layer == SpriteLayer.Standing
                        ? (ulong)Math.Max(0.0, (draw.SortY + SortOffset) * SortSteps) : 0UL;
                    _keys[count++] = ((ulong)draw.Layer << LayerShift) | (depth << IndexBits) | (uint)i;
                }
            }

            Array.Sort(_keys, 0, count);
            return count;
        }
    }
}
