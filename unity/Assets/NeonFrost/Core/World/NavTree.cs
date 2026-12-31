using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Baum der kürzesten Wege zu EINEM Ziel. Er wächst vom Ziel aus und immer in derselben Reihenfolge, nur so weit, wie
    /// jemand fragt: Alle Verfolger desselben Bruders teilen ihn sich, und wer wann fragt, ändert keinen einzigen Weg.
    /// Das ist A* ohne Schätzung; eine Schätzung gälte nur für einen Start und machte das Teilen unmöglich.
    /// </summary>
    internal sealed class NavTree
    {
        // Umweg, den jemand lieber geht, als eine Tür zu öffnen.
        private const float DoorCostPx = 12f;
        private const float LockedDoorCostPx = 24f;

        private readonly TileMap map;
        private readonly NavHeap open = new NavHeap();

        // Rang, in dem ein Knoten endgültig wurde; 0 heißt: noch nicht.
        private int[] ranks = Array.Empty<int>();
        private int[] next = Array.Empty<int>();
        private float[] costs = Array.Empty<float>();
        private int closedCount;

        public NavTree(TileMap map)
        {
            this.map = map;
        }

        public NavLayer Layer { get; private set; }
        public int Goal { get; private set; }

        /// <summary>Zuletzt gebraucht; der älteste Baum weicht einem neuen.</summary>
        public int LastUse { get; set; }

        /// <summary>Fängt für ein neues Ziel von vorn an und benutzt den Speicher weiter.</summary>
        public void Start(NavLayer layer, int goal)
        {
            Layer = layer;
            Goal = goal;
            closedCount = 0;
            open.Clear();
            if (ranks.Length != layer.NodeCount)
            {
                ranks = new int[layer.NodeCount];
                next = new int[layer.NodeCount];
                costs = new float[layer.NodeCount];
            }
            else
            {
                Array.Clear(ranks, 0, ranks.Length);
            }

            Array.Fill(costs, float.MaxValue);
            costs[goal] = 0f;
            next[goal] = goal;
            open.Push(goal, 0f);
        }

        /// <summary>
        /// Führt von hier ein Weg zum Ziel, der unter den ersten nodeBudget Knoten des Baums liegt? Die Antwort hängt nicht
        /// davon ab, wie weit der Baum schon gewachsen ist.
        /// </summary>
        public bool Reaches(int node, int nodeBudget)
        {
            while (ranks[node] == 0 && closedCount < nodeBudget && open.TryPop(out int current))
            {
                Close(current);
            }

            return IsWithin(node, nodeBudget);
        }

        /// <summary>Nächster Knoten auf dem Weg zum Ziel; das Ziel zeigt auf sich selbst.</summary>
        public int Next(int node)
        {
            return next[node];
        }

        /// <summary>
        /// Knoten des Baums, der einem Ort am nächsten liegt. Zählt genau die ersten nodeBudget Knoten, damit auch hier kein
        /// früherer Frager die Antwort verschiebt.
        /// </summary>
        public int NearestTo(Vec2 pos, int nodeBudget)
        {
            while (closedCount < nodeBudget && open.TryPop(out int current))
            {
                Close(current);
            }

            int best = Goal;
            float bestDistance = float.MaxValue;
            for (int node = 0; node < ranks.Length; node++)
            {
                if (IsWithin(node, nodeBudget) && Vec2.DistanceSquared(Layer.PosOf(node), pos) < bestDistance)
                {
                    best = node;
                    bestDistance = Vec2.DistanceSquared(Layer.PosOf(node), pos);
                }
            }

            return best;
        }

        private bool IsWithin(int node, int nodeBudget)
        {
            return ranks[node] > 0 && ranks[node] <= nodeBudget;
        }

        private void Close(int node)
        {
            if (ranks[node] > 0)
            {
                return;
            }

            closedCount++;
            ranks[node] = closedCount;
            foreach (NavEdge edge in Layer.EdgesOf(node))
            {
                if (ranks[edge.Node] > 0)
                {
                    continue;
                }

                float cost = costs[node] + edge.Cost + DoorCost(node, edge.Node);
                if (cost < costs[edge.Node])
                {
                    costs[edge.Node] = cost;
                    next[edge.Node] = node;
                    open.Push(edge.Node, cost);
                }
            }
        }

        /// <summary>Aufpreis beim Betreten einer Türkachel; wer Schlösser nicht öffnen darf, in dessen Netz kommen sie nicht vor.</summary>
        private float DoorCost(int from, int to)
        {
            string kind = KindOf(to);
            bool isEntering = KindOf(from) != kind;
            return !isEntering ? 0f : kind == TileKeys.Door ? DoorCostPx : kind == TileKeys.LockedDoor ? LockedDoorCostPx : 0f;
        }

        private string KindOf(int node)
        {
            return map.At(Layer.TileXOf(node), Layer.TileYOf(node)).Id;
        }
    }

    /// <summary>Kleiner Vorrang-Stapel: gibt den billigsten Knoten heraus, bei Gleichstand den mit der kleineren Nummer.</summary>
    internal sealed class NavHeap
    {
        private readonly List<NavEdge> items = new List<NavEdge>();

        public void Clear()
        {
            items.Clear();
        }

        public void Push(int node, float cost)
        {
            items.Add(new NavEdge(node, cost));
            int child = items.Count - 1;
            while (child > 0 && IsBefore(child, (child - 1) / 2))
            {
                Swap(child, (child - 1) / 2);
                child = (child - 1) / 2;
            }
        }

        public bool TryPop(out int node)
        {
            node = 0;
            if (items.Count == 0)
            {
                return false;
            }

            node = items[0].Node;
            items[0] = items[items.Count - 1];
            items.RemoveAt(items.Count - 1);
            Sink();
            return true;
        }

        private void Sink()
        {
            int parent = 0;
            while (true)
            {
                int best = parent;
                for (int child = parent * 2 + 1; child <= parent * 2 + 2 && child < items.Count; child++)
                {
                    if (IsBefore(child, best))
                    {
                        best = child;
                    }
                }

                if (best == parent)
                {
                    return;
                }

                Swap(parent, best);
                parent = best;
            }
        }

        private bool IsBefore(int a, int b)
        {
            return items[a].Cost < items[b].Cost || items[a].Cost == items[b].Cost && items[a].Node < items[b].Node;
        }

        private void Swap(int a, int b)
        {
            (items[a], items[b]) = (items[b], items[a]);
        }
    }
}
