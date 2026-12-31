using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.World
{
    /// <summary>Misst, wie nah etwas am nächsten Bruder ist; danach richtet sich, wer bei vielen Zeichen Vorrang hat.</summary>
    internal static class NearBrothers
    {
        public static float DistanceSquared(FloorState floor, Vec2 pos)
        {
            float best = float.MaxValue;
            for (int i = 0; i < floor.Players.Count; i++)
            {
                best = MathF.Min(best, Vec2.DistanceSquared(floor.Players[i].Pos, pos));
            }

            return best;
        }
    }
}
