using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>Beschreibt, wer einen Weg sucht und was er darf.</summary>
    internal struct PathQuery
    {
        public Vec2 From;
        public Vec2 To;

        /// <summary>
        /// Radius, mit dem die Figur an Wände stößt (MotionService.CollisionRadius). Unter DefaultRadius gilt DefaultRadius.
        /// </summary>
        public float Radius;

        public bool IsFlying;

        /// <summary>Darf durch verriegelte Türen: Schlüsselkarte, Hacker, Konzern und Polizei.</summary>
        public bool CanOpenLocked;

        /// <summary>So viele Knoten darf die Suche höchstens ansehen; 0 heißt PathFinder.DefaultNodeBudget.</summary>
        public int NodeBudget;

        /// <summary>Ohne Weg ans Ziel: so nah heran wie möglich, wenn das spürbar näher ist.</summary>
        public bool AllowPartial;
    }

    /// <summary>
    /// Sucht Wege um Wände und Props herum. Geschlossene Türen gelten als begehbar, verriegelte nur mit Erlaubnis. Gleiche
    /// Frage, gleiche Karte: immer derselbe Weg, auch wenn vorher andere gefragt haben.
    /// </summary>
    internal static class PathFinder
    {
        /// <summary>So viele Knoten darf eine Suche ohne eigene Angabe ansehen; danach gilt der Weg als nicht gefunden.</summary>
        public const int DefaultNodeBudget = 12000;

        /// <summary>Radius, mit dem auch LevelChecker und Bot rechnen.</summary>
        public const float DefaultRadius = 12f;

        // Geradeaus ohne Suche, solange der Blick nicht über mehr als einen Bildschirm geht.
        private const float DirectPx = 640f;

        // So weit fasst die Glättung Wegpunkte zusammen; weiter lohnt die Prüfung nicht.
        private const int SmoothPoints = 40;
        private const float SmoothPx = 460f;

        // So viel näher muss ein halber Weg bringen, damit er sich lohnt.
        private const float PartialGainPx = 48f;

        private const int NearestSpotRings = 2;
        private const int None = -1;

        // Strafen, die jede Entfernung in der Nachbarschaft überwiegen: erst begehbar, dann sichtbar, dann der Rest.
        private const float NotWalkablePx = 1000f;
        private const float NotVisiblePx = 2000f;

        /// <summary>
        /// Schreibt Wegpunkte (ohne den Start, mit genauem Ziel am Ende) nach path; falsch und leer ohne Weg.
        /// </summary>
        public static bool TryFind(FloorState floor, Vec2 from, Vec2 to, List<Vec2> path, bool isFlying = false,
            int nodeBudget = DefaultNodeBudget)
        {
            return TryFind(floor, new PathQuery
            {
                From = from,
                To = to,
                Radius = DefaultRadius,
                IsFlying = isFlying,
                NodeBudget = nodeBudget
            }, path);
        }

        /// <summary>
        /// Wie oben für einen bestimmten Körper. Passt er am Ziel selbst nicht hin, endet der Weg am nächsten Platz davor.
        /// </summary>
        public static bool TryFind(FloorState floor, in PathQuery asked, List<Vec2> path)
        {
            path.Clear();
            // Kleine Körper rechnen wie die Prüfung der Karten; so teilen sich fast alle Figuren ein einziges Netz.
            PathQuery query = asked;
            query.Radius = System.MathF.Max(asked.Radius, DefaultRadius);
            if (!floor.Map.Bounds.Contains(query.From) || !floor.Map.Bounds.Contains(query.To))
            {
                return false;
            }

            if (Vec2.Distance(query.From, query.To) <= DirectPx && IsClear(floor, query, query.From, query.To))
            {
                path.Add(query.To);
                return true;
            }

            NavCache cache = floor.PropGrid.NavFor(floor);
            NavLayer layer = cache.LayerFor(query.Radius, query.IsFlying, query.CanOpenLocked);
            int start = SpotNear(floor, layer, query, query.From);
            int goal = SpotNear(floor, layer, query, query.To);
            if (start == None || goal == None)
            {
                return false;
            }

            int budget = query.NodeBudget > 0 ? query.NodeBudget : DefaultNodeBudget;
            NavTree tree = cache.TreeFor(layer, goal);
            if (tree.Reaches(start, budget))
            {
                AddRoute(tree, start, path);
                if (IsClear(floor, query, path[path.Count - 1], query.To))
                {
                    path.Add(query.To);
                }
            }
            else if (!query.AllowPartial || !TryPartial(cache, layer, query, start, budget, path))
            {
                return false;
            }

            PathSmoother.Smooth(floor, query, path, SmoothPoints, SmoothPx);
            return true;
        }

        /// <summary>
        /// Rechnet die Wegenetze für alle aus, die schon auf der Ebene stehen. Sonst fiele das in die erste Verfolgung und
        /// wäre als Ruckler zu sehen. Auf die Wege hat es keinen Einfluss.
        /// </summary>
        public static void Prepare(FloorState floor, Defs.Tuning.TuningSet tuning)
        {
            NavCache cache = floor.PropGrid.NavFor(floor);
            foreach (Npc npc in floor.Npcs)
            {
                float radius = System.MathF.Max(Services.MotionService.CollisionRadius(tuning, npc), DefaultRadius);
                cache.LayerFor(radius, npc.IsFlying, DoorRights.CanUnlock(tuning.Doors, npc.Faction)).Complete();
            }
        }

        private static bool IsClear(FloorState floor, in PathQuery query, Vec2 from, Vec2 to)
        {
            return SweepTest.IsClear(floor, from, to, query.Radius, query.IsFlying, query.CanOpenLocked);
        }

        private static void AddRoute(NavTree tree, int start, List<Vec2> path)
        {
            for (int node = start; node != tree.Goal; node = tree.Next(node))
            {
                path.Add(tree.Layer.PosOf(node));
                if (tree.Layer.TryLink(node, tree.Next(node), out Vec2 via))
                {
                    path.Add(via);
                }
            }

            path.Add(tree.Layer.PosOf(tree.Goal));
        }

        /// <summary>Geht vom Start aus so weit wie möglich und nimmt den Platz, der dem Ziel am nächsten liegt.</summary>
        private static bool TryPartial(NavCache cache, NavLayer layer, in PathQuery query, int start, int budget, List<Vec2> path)
        {
            NavTree tree = cache.TreeFor(layer, start);
            int best = tree.NearestTo(query.To, budget);
            if (Vec2.Distance(layer.PosOf(best), query.To) > Vec2.Distance(query.From, query.To) - PartialGainPx)
            {
                return false;
            }

            AddRoute(tree, best, path);
            path.Reverse();
            return true;
        }

        private static float Penalty(FloorState floor, in PathQuery query, Vec2 pos, Vec2 spot)
        {
            return IsClear(floor, query, pos, spot) ? 0f : LineOfSight.IsClear(floor, pos, spot) ? NotWalkablePx : NotVisiblePx;
        }

        /// <summary>
        /// Knoten, den man von hier geraden Weges erreicht, der nächste zuerst. Gibt es keinen (der Körper passt
        /// hier gar nicht hin), der nächste in Sichtweite; ohne Sicht irgendeiner daneben.
        /// </summary>
        private static int SpotNear(FloorState floor, NavLayer layer, in PathQuery query, Vec2 pos)
        {
            TileMap map = floor.Map;
            int centerX = map.ToTile(pos.X);
            int centerY = map.ToTile(pos.Y);
            int best = None;
            float bestScore = float.MaxValue;
            for (int y = centerY - NearestSpotRings; y <= centerY + NearestSpotRings; y++)
            {
                for (int x = centerX - NearestSpotRings; x <= centerX + NearestSpotRings; x++)
                {
                    if (!map.Contains(x, y) || SweepTest.IsWall(map, x, y, query.CanOpenLocked))
                    {
                        continue;
                    }

                    int first = layer.FirstNode(x, y, out int count);
                    for (int node = first; node < first + count; node++)
                    {
                        if (!layer.IsFree(node))
                        {
                            continue;
                        }

                        float distance = Vec2.Distance(layer.PosOf(node), pos);
                        if (distance >= bestScore)
                        {
                            continue;
                        }

                        float score = distance + Penalty(floor, query, pos, layer.PosOf(node));
                        if (score < bestScore)
                        {
                            best = node;
                            bestScore = score;
                        }
                    }
                }
            }

            return best;
        }
    }
}
