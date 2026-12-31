using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Verzeichnet, welche Prop-Körper in welche Kachel ragen. Props bewegen sich nie; ob einer noch steht, fragt der Benutzer
    /// selbst (Prop.HasBody). Darum muss das Verzeichnis nach dem Bau nie geändert werden.
    /// </summary>
    internal sealed class PropGrid
    {
        private readonly TileMap map;
        private readonly List<Prop>[] cells;
        private NavCache nav;

        public PropGrid(TileMap map, IReadOnlyList<Prop> props)
        {
            this.map = map;
            cells = new List<Prop>[map.Width * map.Height];
            foreach (Prop prop in props)
            {
                if (prop.Def.Body != null)
                {
                    Add(prop);
                }
            }
        }

        /// <summary>Props, deren Körper diese Kachel berührt, aufsteigend nach Kennung.</summary>
        public IReadOnlyList<Prop> At(int x, int y)
        {
            List<Prop> found = map.Contains(x, y) ? cells[y * map.Width + x] : null;
            return found ?? (IReadOnlyList<Prop>)Array.Empty<Prop>();
        }

        /// <summary>
        /// Zwischenspeicher der Wegsuche. Er hängt hier, weil er genau so lange gilt wie die Ebene und zu ihren festen Dingen
        /// gehört, nicht zum Spielzustand.
        /// </summary>
        public NavCache NavFor(FloorState floor)
        {
            nav = nav ?? new NavCache(floor);
            return nav;
        }

        private void Add(Prop prop)
        {
            RectF body = prop.Body;
            for (int y = map.ToTile(body.Top); y <= map.ToTile(body.Bottom); y++)
            {
                for (int x = map.ToTile(body.Left); x <= map.ToTile(body.Right); x++)
                {
                    if (map.Contains(x, y))
                    {
                        int index = y * map.Width + x;
                        cells[index] = cells[index] ?? new List<Prop>();
                        cells[index].Add(prop);
                    }
                }
            }
        }
    }
}
