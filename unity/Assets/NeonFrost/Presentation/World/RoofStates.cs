using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Weiß je Haus, wie dicht sein Dach ist: zu, bis ein Bruder darin oder in der Tür steht, und durchscheinend, solange
    /// darin ein Gegner kämpft. Beide Bildhälften teilen diesen Stand. Arenen haben kein Dach.
    /// </summary>
    internal sealed class RoofStates
    {
        public const int None = -1;

        private readonly SceneRoofs _tuning;
        private FloorState _floor;
        private int[] _house = Array.Empty<int>();
        private float[] _alpha = Array.Empty<float>();
        private float[] _alarmLeft = Array.Empty<float>();
        private bool[] _isEntered = Array.Empty<bool>();

        public RoofStates(SceneRoofs tuning)
        {
            _tuning = tuning;
        }

        public void Update(FloorState floor, float deltaSeconds)
        {
            bool isNew = floor != _floor;
            if (isNew)
            {
                _floor = floor;
                Read(floor.Level, floor.Map);
            }

            Array.Clear(_isEntered, 0, _isEntered.Length);
            for (int i = 0; i < floor.Players.Count; i++)
            {
                int house = HouseAt(floor.Players[i].Pos);
                if (house != None)
                {
                    _isEntered[house] = true;
                }
            }

            for (int i = 0; i < _alarmLeft.Length; i++)
            {
                _alarmLeft[i] = MathF.Max(0f, _alarmLeft[i] - deltaSeconds);
            }

            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                Npc npc = floor.Npcs[i];
                int house = npc.IsStanding && !npc.IsAlly && npc.Brain.Mood == NpcMood.Combat ? HouseAt(npc.Pos) : None;
                if (house != None)
                {
                    _alarmLeft[house] = _tuning.AlarmHoldSeconds;
                }
            }

            for (int i = 0; i < _alpha.Length; i++)
            {
                float wanted = _isEntered[i] ? 0f : _alarmLeft[i] > 0f ? _tuning.AlarmAlpha : 1f;
                _alpha[i] = isNew ? wanted : MathUtil.Approach(_alpha[i], wanted, deltaSeconds / _tuning.FadeSeconds);
            }
        }

        /// <summary>Nummer des überdachten Hauses an diesem Ort, Wände und Türen eingeschlossen, sonst None.</summary>
        public int HouseAt(Vec2 pos)
        {
            return HouseAt(_floor.Map.ToTile(pos.X), _floor.Map.ToTile(pos.Y));
        }

        public int HouseAt(int x, int y)
        {
            return _floor.Map.Contains(x, y) ? _house[y * _floor.Map.Width + x] : None;
        }

        /// <summary>Deckkraft des Dachs: 0 offen, 1 zu.</summary>
        public float AlphaOf(int house)
        {
            return _alpha[house];
        }

        /// <summary>Wahr: Was hier steht, liegt ganz unter einem geschlossenen Dach. Die Südwand schaut darunter hervor.</summary>
        public bool Hides(Vec2 pos)
        {
            return CoverAt(pos) >= 1f;
        }

        /// <summary>Deckkraft des Dachs über diesem Ort im Haus; 0 im Freien und an der Südwand.</summary>
        public float CoverAt(Vec2 pos)
        {
            int house = HouseAt(pos);
            return house != None && house == HouseAt(pos + new Vec2(0f, _floor.Map.TileSize)) ? _alpha[house] : 0f;
        }

        /// <summary>
        /// Wohin ein Zeichen zeigt: Ein möglicher Gegner unter einem geschlossenen Dach verrät nur sein Haus, nicht seinen Platz
        /// darin. Dinge, Funde und Geiseln bleiben, wo sie sind.
        /// </summary>
        public Vec2 PlaceToShow(FloorState floor, int id, Vec2 pos)
        {
            return Hides(pos) && floor.FindNpc(id) is Npc npc && npc.Faction != Faction.Civil && !npc.IsAlly ? HouseCenter(pos) : pos;
        }

        /// <summary>Mitte des Hauses, zu dem dieser Ort gehört; ohne Haus der Ort selbst.</summary>
        public Vec2 HouseCenter(Vec2 pos)
        {
            int house = HouseAt(pos);
            if (house == None)
            {
                return pos;
            }

            TileRect tiles = _floor.Level.Buildings[house].OuterTiles[0];
            return new Vec2(tiles.X + tiles.Width * 0.5f, tiles.Y + tiles.Height * 0.5f) * _floor.Map.TileSize;
        }

        private void Read(LevelDef level, TileMap map)
        {
            _house = new int[map.Width * map.Height];
            Array.Fill(_house, None);
            _alpha = new float[level.Buildings.Count];
            _alarmLeft = new float[level.Buildings.Count];
            _isEntered = new bool[level.Buildings.Count];
            for (int i = 0; i < level.Buildings.Count; i++)
            {
                if (level.Buildings[i].Kind != RoomKind.Arena)
                {
                    Fill(map, level.Buildings[i].OuterTiles, i);
                }
            }

            // Abgeschrägte Ecken sind Straße.
            foreach (LevelCutCorner corner in level.CutCorners)
            {
                if (map.Contains(corner.TileX, corner.TileY))
                {
                    _house[corner.TileY * map.Width + corner.TileX] = None;
                }
            }
        }

        private void Fill(TileMap map, IReadOnlyList<TileRect> rects, int house)
        {
            foreach (TileRect rect in rects)
            {
                for (int y = rect.Y; y < rect.Y + rect.Height; y++)
                {
                    for (int x = rect.X; x < rect.X + rect.Width; x++)
                    {
                        if (map.Contains(x, y))
                        {
                            _house[y * map.Width + x] = house;
                        }
                    }
                }
            }
        }
    }
}
