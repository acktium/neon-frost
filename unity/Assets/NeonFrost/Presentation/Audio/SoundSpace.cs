using System;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>Trägt, wie ein Klang am Ohr des Hörers ankommt.</summary>
    public struct HeardSound
    {
        public float Gain;
        public float Pan;
        public float Muffle;
    }

    /// <summary>
    /// Rechnet, wie laut, von wo und wie dumpf ein Ort klingt. Hörer ist der nächste stehende Bruder; liegt jeder, der
    /// nächste überhaupt. Wände und Fenster auf der geraden Strecke dämpfen.
    /// </summary>
    public sealed class SoundSpace
    {
        private readonly AudioTuning _tuning;

        public SoundSpace(AudioTuning tuning)
        {
            _tuning = tuning;
        }

        /// <summary>Bruder, der diesen Ort hört; null, wenn keiner mitspielt.</summary>
        public static Player ListenerFor(FloorState floor, Vec2 pos)
        {
            Player best = null;
            foreach (Player player in floor.Players)
            {
                bool isBetter = best == null || (best.IsDowned && !player.IsDowned)
                    || (best.IsDowned == player.IsDowned
                        && Vec2.DistanceSquared(player.Pos, pos) < Vec2.DistanceSquared(best.Pos, pos));
                best = isBetter ? player : best;
            }

            return best;
        }

        /// <summary>Pegel 0, wenn nichts zu hören ist.</summary>
        public HeardSound Hear(FloorState floor, in SoundRequest request)
        {
            if (!request.IsPlaced)
            {
                return new HeardSound { Gain = request.Level, Pan = request.Pan, Muffle = request.Muffle };
            }

            Player listener = ListenerFor(floor, request.Pos);
            if (listener == null)
            {
                return default;
            }

            Vec2 way = request.Pos - listener.Pos;
            float radius = request.Sound.RadiusPx;
            float distance = way.Length;
            if (distance >= radius)
            {
                return request.IsMandatory
                    ? new HeardSound { Gain = request.Sound.MinGain, Pan = FarPan(way.X), Muffle = _tuning.WallMuffle }
                    : default;
            }

            CountObstacles(floor.Map, listener.Pos, request.Pos, out int walls, out int windows);
            bool changesRoom = ChangesRoom(floor, listener.Pos, request.Pos);
            float muffle = Muffle(walls, windows, changesRoom);
            float gain = request.Level * Falloff(distance, radius) * Keep(request.Sound, walls, windows, changesRoom);
            return new HeardSound
            {
                Gain = request.IsMandatory ? MathF.Max(gain, request.Sound.MinGain) : gain, Pan = NearPan(way, muffle), Muffle = muffle
            };
        }

        /// <summary>Wie dumpf ein Ort vom anderen aus klingt: 0 klar, 1 ganz dumpf.</summary>
        public float MuffleBetween(FloorState floor, Vec2 from, Vec2 to)
        {
            CountObstacles(floor.Map, from, to, out int walls, out int windows);
            return Muffle(walls, windows, ChangesRoom(floor, from, to));
        }

        /// <summary>Pegelanteil nach Entfernung: 1 an der Quelle, 0 am Rand der Hörweite.</summary>
        public float Falloff(float distance, float radius)
        {
            if (distance >= radius)
            {
                return 0f;
            }

            float near = 1f / (1f + MathF.Pow(distance / (_tuning.NearFraction * radius), _tuning.NearPower));
            float edge = _tuning.EdgeFraction * radius;
            return distance <= edge ? near : near * MathF.Pow((radius - distance) / (radius - edge), _tuning.EdgePower);
        }

        /// <summary>Zählt Wände und Fenster zwischen zwei Orten; jede Wandkachel zählt, die Endkacheln zählen nicht.</summary>
        public static void CountObstacles(TileMap map, Vec2 from, Vec2 to, out int walls, out int windows)
        {
            walls = 0;
            windows = 0;
            int endX = map.ToTile(to.X);
            int endY = map.ToTile(to.Y);
            int lastX = map.ToTile(from.X);
            int lastY = map.ToTile(from.Y);

            // Eine Probe je Viertelkachel genügt: Dünner als eine Kachel ist keine Wand.
            int steps = (int)MathF.Ceiling(Vec2.Distance(from, to) / (map.TileSize * 0.25f));
            for (int i = 1; i < steps; i++)
            {
                Vec2 at = Vec2.Lerp(from, to, i / (float)steps);
                int x = map.ToTile(at.X);
                int y = map.ToTile(at.Y);
                if (x == lastX && y == lastY)
                {
                    continue;
                }

                lastX = x;
                lastY = y;
                bool isEnd = x == endX && y == endY;
                bool isSolid = !isEnd && map.At(x, y).IsSolid;
                bool isWall = isSolid && map.At(x, y).BlocksSight;
                bool isWindow = isSolid && !isWall;
                walls += isWall ? 1 : 0;
                windows += isWindow ? 1 : 0;
            }
        }

        private static bool ChangesRoom(FloorState floor, Vec2 from, Vec2 to)
        {
            return (floor.RoomAt(from) == null) != (floor.RoomAt(to) == null);
        }

        private float Muffle(int walls, int windows, bool changesRoom)
        {
            return MathUtil.Clamp01(walls * _tuning.WallMuffle + windows * _tuning.WindowMuffle
                + (changesRoom ? _tuning.RoomMuffle : 0f));
        }

        private float Keep(SoundDef sound, int walls, int windows, bool changesRoom)
        {
            float keep = MathF.Pow(sound.WallKeep, Math.Min(walls, _tuning.MaxWalls))
                * MathF.Pow(_tuning.WindowKeep, Math.Min(windows, _tuning.MaxWindows));
            return changesRoom ? keep * _tuning.RoomKeep : keep;
        }

        private float NearPan(Vec2 way, float muffle)
        {
            float side = _tuning.PanMax * way.X / (MathF.Abs(way.X) + _tuning.PanHalfPx);
            return side / (1f + MathF.Abs(way.Y) / _tuning.PanDepthPx) * (1f - _tuning.PanMuffleLoss * muffle);
        }

        private float FarPan(float dx)
        {
            return _tuning.FarPanMax * dx / (MathF.Abs(dx) + _tuning.FarPanHalfPx);
        }
    }
}
