using System;
using System.Collections.Generic;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Sammelt die Bilder einer Ansicht nach Schichten und gibt sie fertig sortiert ab: erst die Schicht, in der stehenden
    /// Schicht dann der Fußpunkt, sonst die Reihenfolge des Hinzufügens. Nach dem Einlaufen fordert er keinen Speicher an.
    /// </summary>
    internal sealed class ViewCanvas
    {
        private const int LayerCount = (int)SpriteLayer.Weather + 1;

        // Sortierschlüssel: Fußpunkt in 1/256 Pixel über den Bits für den Platz in der Liste.
        private const int IndexBits = 20;
        private const float StepsPerPixel = 256f;
        private const long KeyOffset = 1L << 30;

        private readonly List<SpriteDraw>[] _layers = new List<SpriteDraw>[LayerCount];
        private long[] _order = new long[2048];

        public ViewCanvas()
        {
            for (int i = 0; i < LayerCount; i++)
            {
                _layers[i] = new List<SpriteDraw>(256);
            }
        }

        public void Clear()
        {
            for (int i = 0; i < LayerCount; i++)
            {
                _layers[i].Clear();
            }
        }

        public void Add(in SpriteDraw draw)
        {
            _layers[(int)draw.Layer].Add(draw);
        }

        /// <summary>Hängt alles in Zeichenreihenfolge an die Liste der Ansicht.</summary>
        public void FlushTo(List<SpriteDraw> target)
        {
            for (int layer = 0; layer < LayerCount; layer++)
            {
                if (layer == (int)SpriteLayer.Standing)
                {
                    FlushSorted(_layers[layer], target);
                }
                else
                {
                    FlushInOrder(_layers[layer], target);
                }
            }
        }

        // SortY trägt hier den Platz in der Liste, damit auch ein Zeichner, der nur Schicht und SortY kennt, richtig liegt.
        private static void FlushInOrder(List<SpriteDraw> layer, List<SpriteDraw> target)
        {
            for (int i = 0; i < layer.Count; i++)
            {
                SpriteDraw draw = layer[i];
                draw.SortY = i;
                target.Add(draw);
            }
        }

        private void FlushSorted(List<SpriteDraw> layer, List<SpriteDraw> target)
        {
            if (_order.Length < layer.Count)
            {
                _order = new long[layer.Count * 2];
            }

            for (int i = 0; i < layer.Count; i++)
            {
                _order[i] = (((long)MathF.Round(layer[i].SortY * StepsPerPixel) + KeyOffset) << IndexBits) | (long)i;
            }

            Array.Sort(_order, 0, layer.Count);
            const long IndexMask = (1L << IndexBits) - 1L;
            for (int i = 0; i < layer.Count; i++)
            {
                target.Add(layer[(int)(_order[i] & IndexMask)]);
            }
        }
    }
}
