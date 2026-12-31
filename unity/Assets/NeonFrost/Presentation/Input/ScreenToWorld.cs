using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Input
{
    /// <summary>
    /// Rechnet den Mauspunkt in einen Weltpunkt um, immer mit der Ansicht des eigenen Bruders. Zeigt die Maus in die
    /// fremde Hälfte, wird die eigene Ansicht gedacht verlängert: Die Zielrichtung springt an der Trennlinie nie.
    /// </summary>
    public static class ScreenToWorld
    {
        public static Vec2 Convert(FramePlan plan, int brother, Vec2 logicalPoint)
        {
            return Convert(plan.ViewOf(brother), logicalPoint);
        }

        public static Vec2 Convert(ViewPlan view, Vec2 logicalPoint)
        {
            return view.LogicalToWorld(logicalPoint);
        }
    }
}
