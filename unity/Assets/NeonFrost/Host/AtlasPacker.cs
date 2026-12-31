using System;

namespace NeonFrost.Host
{
    /// <summary>
    /// Verteilt Rechtecke in Reihen auf quadratische Seiten. Es verkleinert nie ein Bild; Texture2D.PackTextures täte das still.
    /// Dicht wird es, wenn die Rechtecke nach Höhe absteigend kommen.
    /// </summary>
    internal sealed class AtlasPacker
    {
        private readonly int _size;
        private int _page;
        private int _x;
        private int _y;
        private int _rowHeight;

        public AtlasPacker(int size) => _size = size;

        /// <summary>Platz für das nächste Rechteck: Seite ab 0 und linke untere Ecke.</summary>
        public (int Page, int X, int Y) Place(int width, int height)
        {
            if (width > _size || height > _size)
            {
                throw new ArgumentException("Ein Bild mit " + width + " x " + height + " passt nicht auf eine Atlasseite mit "
                    + _size + " Bildpunkten.");
            }

            if (_x + width > _size)
            {
                _x = 0;
                _y += _rowHeight;
                _rowHeight = 0;
            }

            if (_y + height > _size)
            {
                _page++;
                _x = 0;
                _y = 0;
                _rowHeight = 0;
            }

            int left = _x;
            _x += width;
            _rowHeight = Math.Max(_rowHeight, height);
            return (_page, left, _y);
        }
    }
}
