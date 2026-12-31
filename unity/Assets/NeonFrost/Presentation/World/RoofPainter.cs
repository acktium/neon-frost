using System.Collections.Generic;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt geschlossene Dächer über die Häuser und blendet sie nach RoofStates aus. Sie decken Innenraum und Bewohner, nie die
    /// Straße davor; ein offenes Auftragsziel darunter bekommt ein Zeichen über dem Dach. Schilder, Sprechblasen und
    /// Hack-Anzeigen liegen in der Oberfläche und damit immer darüber.
    /// </summary>
    internal sealed class RoofPainter
    {
        private const float GoalPx = 24f;
        private const float GoalLiftPx = 30f;
        private const float GoalBobPx = 2f;
        private const float VisibleFrom = 0.01f;

        private readonly RoofStates _states;
        private readonly RoofBuilder _builder;
        private readonly SpriteRef _goal;
        private readonly List<RoofBuilder.Roof> _roofs = new List<RoofBuilder.Roof>();
        private readonly List<SpriteDraw> _draws = new List<SpriteDraw>(1024);
        private FloorState _floor;

        public RoofPainter(RoofStates states, SceneRoofs tuning, TileSpriteDef tiles, SpriteCatalog sprites)
        {
            _states = states;
            _builder = new RoofBuilder(states, tuning, tiles, sprites);
            _goal = sprites.Find("icons/marker_objective");
        }

        /// <summary>Baut alle Dächer einer neuen Ebene; danach ändert sich nur noch ihre Deckkraft.</summary>
        public void Refresh(FloorState floor)
        {
            if (floor != _floor)
            {
                _floor = floor;
                _roofs.Clear();
                _draws.Clear();
                _builder.Build(floor, _roofs, _draws);
            }
        }

        public void Paint(PaintScene scene)
        {
            for (int i = 0; i < _roofs.Count; i++)
            {
                RoofBuilder.Roof roof = _roofs[i];
                float alpha = _states.AlphaOf(roof.House);
                if (alpha < VisibleFrom || !roof.Area.Overlaps(scene.Reach))
                {
                    continue;
                }

                for (int j = roof.First; j < roof.End; j++)
                {
                    SpriteDraw draw = _draws[j];
                    if (Touches(scene.Reach, draw))
                    {
                        draw.Color = draw.Color.Faded(alpha);
                        scene.Canvas.Add(draw);
                    }
                }
            }

            PaintGoals(scene);
        }

        // Die Bilder sind höchstens so weit von ihrem Ankerpunkt entfernt, wie sie groß sind.
        private static bool Touches(RectF reach, in SpriteDraw draw)
        {
            return draw.Position.X + draw.Size.X >= reach.Left && draw.Position.X - draw.Size.X <= reach.Right
                && draw.Position.Y + draw.Size.Y >= reach.Top && draw.Position.Y - draw.Size.Y <= reach.Bottom;
        }

        private void PaintGoals(PaintScene scene)
        {
            IReadOnlyList<Objective> objectives = scene.Floor.Objectives;
            for (int i = 0; i < objectives.Count; i++)
            {
                for (int j = 0; j < objectives[i].Targets.Count && !objectives[i].IsResolved; j++)
                {
                    if (!HudBlockers.TryLocate(scene.Floor, objectives[i].Targets[j], out Vec2 pos))
                    {
                        continue;
                    }

                    pos = _states.PlaceToShow(scene.Floor, objectives[i].Targets[j], pos);
                    if (!scene.Reach.Contains(pos))
                    {
                        continue;
                    }

                    int house = _states.HouseAt(pos);
                    float alpha = house == RoofStates.None ? 0f : _states.AlphaOf(house);
                    if (alpha >= VisibleFrom)
                    {
                        float lift = GoalLiftPx + GoalBobPx * System.MathF.Sin(scene.Time * 2f);
                        scene.Canvas.Add(new SpriteDraw(_goal, pos - new Vec2(0f, lift), new Vec2(GoalPx, GoalPx), SpriteLayer.Overhead)
                        {
                            Color = Rgba.White.Faded(alpha)
                        });
                    }
                }
            }
        }
    }
}
