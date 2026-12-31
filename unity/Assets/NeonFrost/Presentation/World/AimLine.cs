using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Sagt, wie lang die Ziellinie eines Schützen gezeichnet wird: bis kurz hinter sein Ziel, nie durch eine Wand und nie
    /// weiter, als er schießt. Der Treffer selbst rechnet weiter mit der ganzen Länge.
    /// </summary>
    internal static class AimLine
    {
        private const float BehindTargetPx = 50f;
        private const float MinPx = 90f;
        private const float MaxPx = 520f;
        private const float StepPx = 6f;

        public static float ShownLengthOf(FloorState floor, AttackPlan plan)
        {
            float length = plan.LengthPx;
            Actor target = floor.FindActor(plan.TargetId);
            if (target != null)
            {
                float wanted = Vec2.Distance(plan.Origin, target.Pos) + BehindTargetPx;
                length = MathF.Min(length, MathUtil.Clamp(wanted, MinPx, MaxPx));
            }

            for (float way = StepPx; way < length; way += StepPx)
            {
                if (floor.Map.At(plan.Origin + plan.Direction * way).IsSolid)
                {
                    return way;
                }
            }

            return length;
        }
    }
}
