using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Schreibt Namen über Figuren: bei Elite-Gegnern in der Nähe ihre Implantate, bei Cyberpsychos die Fähigkeit, die sie
    /// gerade ansagen. So muss niemand raten, was ein farbiger Ring bedeutet.
    /// </summary>
    internal sealed class HeadLabels
    {
        private const float AboveFootPx = 78f;
        private const float LineLogical = 13f;
        private const float NameSize = 11f;
        private const float AbilitySize = 15f;
        private const float BoxWidth = 220f;
        private const float BoxHeight = 18f;

        private static readonly Rgba AbilityColor = new Rgba(255, 110, 100);
        private static readonly Rgba Shadow = new Rgba(8, 8, 16, 210);

        private readonly ContentDb _content;

        public HeadLabels(ContentDb content)
        {
            _content = content;
        }

        public void Paint(FramePlan plan, FloorState floor, float alpha)
        {
            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                Npc npc = floor.Npcs[i];
                if (!npc.IsStanding || npc.IsAlly)
                {
                    continue;
                }

                string ability = AbilityOf(npc);
                bool showsNames = npc.Affixes.Count > 0 && IsNearABrother(floor, npc.Pos);
                if (ability.Length == 0 && !showsNames)
                {
                    continue;
                }

                Vec2 head = Vec2.Lerp(npc.PrevPos, npc.Pos, alpha) - new Vec2(0f, AboveFootPx * (npc.Enemy == null ? 1f : npc.Enemy.Scale));
                for (int v = 0; v < plan.ViewCount; v++)
                {
                    Vec2 at = plan.View(v).WorldToLogical(head);
                    if (plan.View(v).LogicalRect.Contains(at))
                    {
                        PaintOne(plan, npc, at, ability, showsNames);
                    }
                }
            }
        }

        private static void Write(FramePlan plan, Vec2 at, string text, float size, Rgba color)
        {
            RectF box = RectF.FromCenter(at, BoxWidth, BoxHeight);
            plan.Ui.Add(UiItem.Text(new RectF(box.X + 1f, box.Y + 1f, box.Width, box.Height), text, size, Shadow, UiAlign.Center));
            plan.Ui.Add(UiItem.Text(box, text, size, color, UiAlign.Center));
        }

        private string AbilityOf(Npc npc)
        {
            bool announces = npc.Brain.IsSpecialAttack && npc.Brain.Plan != null && !npc.Brain.Plan.IsDue && npc.Origin != null;
            return announces && npc.Origin.PsychoAbility.Length > 0
                ? _content.Tuning.Psycho.Abilities[npc.Origin.PsychoAbility].Name
                : "";
        }

        private bool IsNearABrother(FloorState floor, Vec2 pos)
        {
            float within = _content.Tuning.Feedback.SignNamesWithinPx;
            for (int i = 0; i < floor.Players.Count; i++)
            {
                if (Vec2.DistanceSquared(floor.Players[i].Pos, pos) <= within * within)
                {
                    return true;
                }
            }

            return false;
        }

        private void PaintOne(FramePlan plan, Npc npc, Vec2 at, string ability, bool showsNames)
        {
            if (showsNames)
            {
                ColorRgb first = _content.Affixes[npc.Affixes[0]].Color;
                for (int i = npc.Affixes.Count - 1; i >= 0; i--)
                {
                    Write(plan, at, _content.Affixes[npc.Affixes[i]].Name, NameSize, new Rgba(first.R, first.G, first.B));
                    at -= new Vec2(0f, LineLogical);
                }
            }

            if (ability.Length > 0)
            {
                Write(plan, at, ability, AbilitySize, AbilityColor);
            }
        }
    }
}
