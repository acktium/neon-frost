using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Sammelt je Bild, was keine Anzeige verdecken darf: Brüder, Bosse, wer gerade auftritt, den offenen Aufzug und offene
    /// Auftragsziele, als Rechtecke im logischen Bild.
    /// </summary>
    public sealed class HudBlockers
    {
        private readonly List<RectF> _rects = new List<RectF>(16);

        public IReadOnlyList<RectF> Rects => _rects;

        public void Collect(FramePlan plan, FloorState floor)
        {
            _rects.Clear();
            for (int i = 0; i < plan.ViewCount; i++)
            {
                ViewPlan view = plan.View(i);
                foreach (Player player in floor.Players)
                {
                    Add(view, player.Pos);
                }

                if (floor.Elevator.IsOpen)
                {
                    Add(view, floor.Elevator.Pos);
                }

                foreach (Npc npc in floor.Npcs)
                {
                    if (npc.IsStanding && (npc.IsBoss || npc.Id == floor.Entrance.ActorId))
                    {
                        AddBig(view, npc);
                    }
                }

                AddTargets(view, floor);
            }
        }

        /// <summary>Liegt etwas Wichtiges unter dieser Fläche?</summary>
        public bool IsCovered(RectF area)
        {
            for (int i = 0; i < _rects.Count; i++)
            {
                if (_rects[i].Overlaps(area))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Ort eines Auftragsziels, ob Prop, Figur oder Fund; falsch, wenn es ihn nicht mehr gibt.</summary>
        public static bool TryLocate(FloorState floor, int id, out Vec2 pos)
        {
            Prop prop = floor.FindProp(id);
            Actor actor = prop == null ? floor.FindActor(id) : null;
            Pickup pickup = prop == null && actor == null ? floor.FindPickup(id) : null;
            pos = prop != null ? prop.Pos : actor != null ? actor.Pos : pickup != null ? pickup.Pos : Vec2.Zero;
            return (prop != null && !prop.IsDestroyed) || (actor != null && actor.IsStanding) || (pickup != null && !pickup.Removed);
        }

        private void AddTargets(ViewPlan view, FloorState floor)
        {
            foreach (Objective objective in floor.Objectives)
            {
                if (objective.IsResolved)
                {
                    continue;
                }

                for (int i = 0; i < objective.Targets.Count; i++)
                {
                    if (TryLocate(floor, objective.Targets[i], out Vec2 pos))
                    {
                        Add(view, pos);
                    }
                }
            }
        }

        private void AddBig(ViewPlan view, Npc npc)
        {
            if (HudLayout.IsVisible(view, npc.Pos))
            {
                RectF figure = HudLayout.FigureOf(view, npc.Pos);
                float half = figure.Width * 0.5f;
                float scale = System.MathF.Max(1f, npc.Radius * view.Zoom / half);
                _rects.Add(new RectF(figure.Center.X - half * scale, figure.Bottom - figure.Height * scale, half * 2f * scale,
                    figure.Height * scale));
            }
        }

        private void Add(ViewPlan view, Vec2 pos)
        {
            if (HudLayout.IsVisible(view, pos))
            {
                _rects.Add(HudLayout.FigureOf(view, pos));
            }
        }
    }
}
