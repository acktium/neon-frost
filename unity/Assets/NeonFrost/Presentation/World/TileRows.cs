using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Hält fertige Kachelbilder der ganzen Karte zeilenweise; so findet eine Ansicht ihren Teil ohne Suche.</summary>
    internal sealed class TileRows
    {
        private readonly List<SpriteDraw> _draws = new List<SpriteDraw>(4096);
        private int[] _starts = Array.Empty<int>();
        private int _rows;

        public int Count => _draws.Count;

        /// <summary>Leert alles und stellt sich auf so viele Kachelzeilen ein; danach je Zeile StartRow.</summary>
        public void Begin(int rows)
        {
            _draws.Clear();
            _rows = rows;
            if (_starts.Length < rows + 1)
            {
                _starts = new int[rows + 1];
            }

            Array.Clear(_starts, 0, _starts.Length);
        }

        public void Add(int row, in SpriteDraw draw)
        {
            _draws.Add(draw);
            _starts[row + 1] = _draws.Count;
        }

        /// <summary>Schließt eine Zeile ab, auch wenn nichts in ihr liegt.</summary>
        public void EndRow(int row)
        {
            _starts[row + 1] = _draws.Count;
        }

        /// <summary>Kopiert, was in den Kachelzeilen firstRow bis lastRow liegt und das Rechteck waagrecht berührt.</summary>
        public void CopyTo(ViewCanvas canvas, int firstRow, int lastRow, RectF reach)
        {
            int first = Math.Max(0, firstRow);
            int last = Math.Min(_rows - 1, lastRow);
            if (first > last)
            {
                return;
            }

            for (int i = _starts[first]; i < _starts[last + 1]; i++)
            {
                SpriteDraw draw = _draws[i];
                if (draw.Position.X < reach.Right && draw.Position.X + draw.Size.X > reach.Left)
                {
                    canvas.Add(draw);
                }
            }
        }
    }
}
