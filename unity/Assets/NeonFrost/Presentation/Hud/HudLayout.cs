using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Legt fest, wo welche Anzeige steht: Brüder unten in ihrer Ansicht, Lauf und Aufträge am oberen Rand.</summary>
    public static class HudLayout
    {
        public const float PanelWidth = 296f;
        public const float PanelHeight = 112f;

        /// <summary>Zeile über dem Kasten eines Bruders: Fund oder Grund, warum etwas nicht ging.</summary>
        public const float LineHeight = 20f;

        private const float CornerWidth = 330f;
        private const float ObjectiveWidth = 292f;
        private const float ObjectiveHeight = 40f;
        private const float ObjectiveFoot = 28f;
        private const int MaxObjectives = 4;
        private const float RunHeight = 58f;

        /// <summary>Oben links: der Auftragskasten in voller Höhe; mit weniger offenen Aufträgen ist er niedriger.</summary>
        public static RectF Objective => ObjectiveOf(MaxObjectives);

        /// <summary>Auftragskasten für so viele offene Aufträge samt der Zeile zum Aufzug.</summary>
        public static RectF ObjectiveOf(int open)
        {
            int shown = System.Math.Min(open, MaxObjectives);
            return new RectF(HudStyle.Margin, HudStyle.Margin, ObjectiveWidth, shown * ObjectiveHeight + ObjectiveFoot);
        }

        /// <summary>Zeile eines Auftrags im Kasten.</summary>
        public static RectF ObjectiveRow(RectF area, int row)
        {
            return new RectF(area.X, area.Y + row * ObjectiveHeight, area.Width, ObjectiveHeight);
        }

        /// <summary>Oben rechts: Credits, Klon-Chips, Fahndung und Alarm.</summary>
        public static RectF Run => new RectF(ViewPlan.LogicalWidth - HudStyle.Margin - CornerWidth * 0.75f, HudStyle.Margin,
            CornerWidth * 0.75f, RunHeight);

        public static RectF Boss => new RectF(ViewPlan.LogicalWidth * 0.5f - 210f, HudStyle.Margin, 420f, 56f);

        public static RectF Toast => new RectF(ViewPlan.LogicalWidth * 0.5f - 330f, 72f, 660f, 36f);

        /// <summary>Schild mit dem Namen der Ebene. Auf einer Bossebene steht es unten: Oben wartet der Boss.</summary>
        public static RectF Banner(bool hasBoss)
        {
            const float height = 72f;
            float width = Toast.Width - 20f;
            return new RectF((ViewPlan.LogicalWidth - width) * 0.5f,
                hasBoss ? ViewPlan.LogicalHeight - HudStyle.Margin - height : Toast.Y, width, height);
        }

        /// <summary>Ansicht, in der dieser Bruder zu sehen ist: seine Hälfte oder das gemeinsame Bild.</summary>
        public static ViewPlan ViewOf(FramePlan plan, int brother)
        {
            return plan.ViewOf(brother);
        }

        /// <summary>Kasten eines Bruders unten in seiner Ansicht.</summary>
        public static RectF PanelOf(FramePlan plan, int brother, int leftBrother)
        {
            RectF view = ViewOf(plan, brother).LogicalRect;
            bool ownsHalf = plan.ViewCount > 1 && view.Width < ViewPlan.LogicalWidth;
            bool onLeft = ownsHalf ? view.Left <= 0f : brother == leftBrother;
            float left = onLeft ? view.Left + HudStyle.Margin : view.Right - HudStyle.Margin - PanelWidth;
            return new RectF(left, view.Bottom - HudStyle.Margin - PanelHeight, PanelWidth, PanelHeight);
        }

        /// <summary>Rechteck einer stehenden Figur im logischen Bild; Pos ist die Mitte des Körpers am Boden.</summary>
        public static RectF FigureOf(ViewPlan view, Vec2 pos)
        {
            const float width = 34f;
            const float above = 40f;
            const float below = 14f;
            Vec2 top = view.WorldToLogical(new Vec2(pos.X - width * 0.5f, pos.Y - above));
            return new RectF(top.X, top.Y, width * view.Zoom, (above + below) * view.Zoom);
        }

        /// <summary>Wahr, wenn der Ort in dieser Ansicht zu sehen ist.</summary>
        public static bool IsVisible(ViewPlan view, Vec2 pos)
        {
            return view.LogicalRect.Contains(view.WorldToLogical(pos));
        }

        public static int IndexOf(BrotherId brother)
        {
            return (int)brother;
        }
    }
}
