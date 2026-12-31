using System.Collections.Generic;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Bewahrt Wegenetze und Bäume einer Ebene auf, bis sich etwas ändert, das Wege öffnet oder schließt. Gehört nicht zum
    /// Spielzustand: Mit leerem und mit vollem Speicher kommen dieselben Wege heraus.
    /// </summary>
    internal sealed class NavCache
    {
        // Obergrenze des Speichers, keine Spielregel; der älteste Eintrag weicht.
        private const int MaxLayers = 12;
        private const int MaxTrees = 8;

        private const byte Walkable = 0;
        private const byte Wall = 1;
        private const byte LockedDoor = 2;

        private readonly FloorState floor;
        private readonly List<NavLayer> layers = new List<NavLayer>();
        private readonly List<NavTree> trees = new List<NavTree>();

        // Ausgediente Bäume; ihr Speicher ist groß und wird wieder benutzt, statt den Aufräumer zu wecken.
        private readonly Stack<NavTree> spare = new Stack<NavTree>();
        private readonly byte[] classes;
        private readonly bool[] hasFallen;
        private int mapVersion = -1;
        private int useCount;

        public NavCache(FloorState floor)
        {
            this.floor = floor;
            classes = new byte[floor.Map.Width * floor.Map.Height];
            hasFallen = new bool[floor.PropList.Count];
        }

        /// <summary>Zahl der aufbewahrten Bäume; für Tests.</summary>
        public int TreeCount => trees.Count;

        public NavLayer LayerFor(float radius, bool isFlying, bool canOpenLocked)
        {
            Refresh();
            foreach (NavLayer known in layers)
            {
                if (known.Radius == radius && known.IsFlying == isFlying && known.CanOpenLocked == canOpenLocked)
                {
                    return known;
                }
            }

            if (layers.Count >= MaxLayers)
            {
                // Mehr Radien kommen im Spiel nicht vor; ein Werkzeug, das viele ausprobiert, fängt einfach von vorn an.
                layers.Clear();
                ForgetTrees();
            }

            var layer = new NavLayer(floor, radius, isFlying, canOpenLocked);
            layers.Add(layer);
            return layer;
        }

        public NavTree TreeFor(NavLayer layer, int goal)
        {
            useCount++;
            NavTree oldest = null;
            foreach (NavTree known in trees)
            {
                if (known.Layer == layer && known.Goal == goal)
                {
                    known.LastUse = useCount;
                    return known;
                }

                oldest = oldest == null || known.LastUse < oldest.LastUse ? known : oldest;
            }

            NavTree tree = oldest;
            if (trees.Count < MaxTrees)
            {
                tree = spare.Count > 0 ? spare.Pop() : new NavTree(floor.Map);
                trees.Add(tree);
            }

            tree.LastUse = useCount;
            tree.Start(layer, goal);
            return tree;
        }

        /// <summary>
        /// Wirft weg, was nicht mehr stimmt, und nur das: Im Netz wird die Umgebung der Änderung neu gerechnet. Eine Tür, die
        /// auf- oder zugeht, ändert für die Wegsuche nichts und kostet darum auch nichts.
        /// </summary>
        private void Refresh()
        {
            bool isStale = NoteFallenProps();
            if (mapVersion != floor.Map.Version)
            {
                mapVersion = floor.Map.Version;
                isStale |= NoteChangedTiles();
            }

            if (isStale)
            {
                ForgetTrees();
            }
        }

        private bool NoteFallenProps()
        {
            bool isChanged = false;
            for (int i = 0; i < hasFallen.Length; i++)
            {
                Prop prop = floor.PropList[i];
                if (hasFallen[i] || prop.Def.Body == null || prop.HasBody)
                {
                    continue;
                }

                hasFallen[i] = true;
                isChanged = true;
                ForgetAround(floor.Map.ToTile(prop.Body.Center.X), floor.Map.ToTile(prop.Body.Center.Y));
            }

            return isChanged;
        }

        private bool NoteChangedTiles()
        {
            bool isChanged = false;
            for (int i = 0; i < classes.Length; i++)
            {
                int x = i % floor.Map.Width;
                int y = i / floor.Map.Width;
                byte found = SweepTest.IsWall(floor.Map, x, y, canOpenLocked: true) ? Wall
                    : floor.Map.At(x, y).Id == TileKeys.LockedDoor ? LockedDoor : Walkable;
                if (classes[i] != found)
                {
                    classes[i] = found;
                    isChanged = true;
                    ForgetAround(x, y);
                }
            }

            return isChanged;
        }

        private void ForgetAround(int tileX, int tileY)
        {
            foreach (NavLayer layer in layers)
            {
                layer.Forget(tileX, tileY);
            }
        }

        private void ForgetTrees()
        {
            foreach (NavTree tree in trees)
            {
                spare.Push(tree);
            }

            trees.Clear();
        }
    }
}
