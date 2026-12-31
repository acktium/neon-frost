using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Zeigt, wem eine Straße gehört: Zeichen und Fahnen am Rand des Reviers, ein Farbfleck unter jedem Mitglied und, solange
    /// die Gang warnt, die Reviergrenze selbst.
    /// </summary>
    internal sealed class GangPainter
    {
        private const int TagPictures = 3;
        private const int TagCount = 7;
        private const float TagTurn = 0.4f;
        private const float TagInsidePx = 14f;
        private const float TagAlpha = 0.75f;
        private const int FlagPictures = 2;
        private const float FlagSpread = 0.75f;
        private const float FlagInsidePx = 40f;

        // Kreise auf dem Boden sind wegen des schrägen Blicks flacher; die Grenze gilt trotzdem im vollen Radius.
        private const float Flatten = 0.85f;

        private const float BorderPx = 3f;
        private const float PulsePerSecond = 1.1f;
        private const float MarkRadiusFactor = 1.35f;
        private const float MarkFlatten = 0.43f;
        private const float MarkAlpha = 0.6f;

        // Im Bandenkrieg schwebt die Farbe zusätzlich über dem Kopf; im Gedränge sieht man den Boden nicht.
        private const float SignAbovePx = 60f;
        private const float SignPx = 8f;

        private readonly SpriteCatalog _sprites;
        private readonly ShapePen _pen;
        private readonly SpriteRef[] _tags = new SpriteRef[TagPictures];
        private readonly SpriteRef[] _flags = new SpriteRef[FlagPictures];
        private readonly SpriteRef _ring;
        private readonly SpriteRef _dot;
        private readonly List<Vec2> _tagSpots = new List<Vec2>();
        private readonly List<Vec2> _flagSpots = new List<Vec2>();
        private readonly List<Rgba> _tagColors = new List<Rgba>();
        private FloorState _floor;

        public GangPainter(SpriteCatalog sprites)
        {
            _sprites = sprites;
            _pen = new ShapePen(sprites) { Glows = true };
            _ring = sprites.Find("fx/ring");
            _dot = sprites.Find("fx/spark_3");
            for (int i = 0; i < TagPictures; i++)
            {
                _tags[i] = sprites.Find("fx/gang_tag_" + i);
            }
        }

        public void Paint(PaintScene scene)
        {
            Refresh(scene.Floor);
            for (int i = 0; i < _tagSpots.Count; i++)
            {
                if (scene.Reach.Contains(_tagSpots[i]))
                {
                    SpriteRef tag = _tags[i % TagPictures];
                    scene.Canvas.Add(new SpriteDraw(tag, _tagSpots[i], _sprites.SizeOf(tag), SpriteLayer.Decal)
                    {
                        Color = _tagColors[i]
                    });
                }
            }

            PaintFlags(scene);
            for (int i = 0; i < scene.Floor.Gangs.Corners.Count; i++)
            {
                GangCorner corner = scene.Floor.Gangs.Corners[i];
                if (corner.Mood == GangMood.Warning)
                {
                    float pulse = 0.5f + 0.5f * MathF.Sin(scene.Time * MathUtil.TwoPi * PulsePerSecond);
                    _pen.Circle(scene.Canvas, corner.Center, corner.RadiusPx, BorderPx, ColorOf(corner).Faded(0.45f + 0.45f * pulse));
                }
            }

            PaintMembers(scene);
        }

        private static Rgba ColorOf(GangCorner corner)
        {
            return new Rgba(corner.Color.R, corner.Color.G, corner.Color.B);
        }

        // Wo Zeichen und Fahnen hängen, ändert sich auf einer Ebene nie.
        private void Refresh(FloorState floor)
        {
            if (floor == _floor)
            {
                return;
            }

            _floor = floor;
            _tagSpots.Clear();
            _tagColors.Clear();
            _flagSpots.Clear();
            for (int i = 0; i < floor.Gangs.Corners.Count; i++)
            {
                GangCorner corner = floor.Gangs.Corners[i];
                float front = (floor.Level.BigStart - corner.Center).Angle;
                for (int tag = 0; tag < TagCount; tag++)
                {
                    float angle = front + TagTurn + tag * MathUtil.TwoPi / TagCount;
                    Vec2 spot = Around(corner, angle, corner.RadiusPx - TagInsidePx);
                    if (IsOutside(floor, spot))
                    {
                        _tagSpots.Add(spot);
                        _tagColors.Add(ColorOf(corner).Faded(TagAlpha));
                    }
                }

                _flagSpots.Add(Around(corner, front - FlagSpread, corner.RadiusPx - FlagInsidePx));
                _flagSpots.Add(Around(corner, front + FlagSpread, corner.RadiusPx - FlagInsidePx));
            }

            for (int i = 0; i < FlagPictures && floor.Gangs.Corners.Count > 0; i++)
            {
                _flags[i] = _sprites.Find("props/gang_flag_" + FloorDef.DistrictKeys[(int)floor.Def.District] + "_" + i);
            }
        }

        private static Vec2 Around(GangCorner corner, float angle, float radius)
        {
            return corner.Center + new Vec2(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius * Flatten);
        }

        private static bool IsOutside(FloorState floor, Vec2 spot)
        {
            int x = floor.Map.ToTile(spot.X);
            int y = floor.Map.ToTile(spot.Y);
            return floor.Map.Contains(x, y) && !floor.Map.IsSolid(x, y) && floor.RoomAt(spot) == null;
        }

        private void PaintFlags(PaintScene scene)
        {
            for (int i = 0; i < _flagSpots.Count; i++)
            {
                Vec2 spot = _flagSpots[i];
                if (scene.Reach.Contains(spot) && IsOutside(scene.Floor, spot))
                {
                    SpriteRef flag = _flags[i / FlagPictures % FlagPictures];
                    scene.Canvas.Add(new SpriteDraw(flag, spot, _sprites.SizeOf(flag), SpriteLayer.Standing) { SortY = spot.Y });
                }
            }
        }

        // Auch die Leute im Bandenkrieg tragen die Farbe ihrer Gang: So sieht man, wer zu wem gehört.
        private void PaintMembers(PaintScene scene)
        {
            for (int i = 0; i < scene.Floor.Npcs.Count; i++)
            {
                Npc npc = scene.Floor.Npcs[i];
                Vec2 pos = Vec2.Lerp(npc.PrevPos, npc.Pos, scene.Alpha);
                GangCorner corner = npc.Faction == Faction.Gang ? scene.Floor.Gangs.CornerOf(npc.Origin.Group) : null;
                if (corner == null || !npc.IsStanding || npc.IsAlly || !scene.Reach.Contains(pos))
                {
                    continue;
                }

                float radius = npc.Radius * MarkRadiusFactor;
                scene.Canvas.Add(new SpriteDraw(_ring, pos, new Vec2(radius * 2f, radius * 2f * MarkFlatten), SpriteLayer.GroundMark)
                {
                    Color = ColorOf(corner).Faded(MarkAlpha)
                });
                if (npc.Brain.WarSide != 0)
                {
                    scene.Canvas.Add(new SpriteDraw(_dot, pos + new Vec2(0f, -SignAbovePx), new Vec2(SignPx, SignPx),
                        SpriteLayer.Overhead) { Color = ColorOf(corner) });
                }
            }
        }
    }
}
