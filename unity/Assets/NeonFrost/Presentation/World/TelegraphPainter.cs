using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt die Ansagen (W-10): genau die Fläche des AttackPlan, der auch über den Treffer entscheidet. Rand und Füllstand
    /// zeigen, wo und wann; sobald die Richtung feststeht, wird der Rand hell. Dazu Einschläge, Blitz und Boss-Erholung.
    /// </summary>
    internal sealed class TelegraphPainter
    {
        private const float RimPx = 2.5f;
        private const float DashPx = 14f;
        private const float ChevronPx = 11f;
        private const float SweepLinePx = 300f;
        private const int SweepArrows = 3;

        // Kugelring: der helle Kreis zieht sich bis zum Abschuss auf das kleine Maß zusammen.
        private const float RingStartPx = 120f;
        private const float RingEndPx = 40f;

        // Spirale und Schwenk: Länge der gezeigten Strahlen und des Bogens, der die Drehrichtung zeigt.
        private const float SpokePx = 260f;
        private const float TurnArcRadians = 0.3f;

        // Schmalere Linien sind Schusslinien; breitere (Ansturm, Kette) bekommen einen Rand.
        private const float CorridorFromHalfWidthPx = 8f;

        // Unter dieser Streuung lohnt kein eigener Fächer.
        private const float ShownSpreadRadians = 0.03f;

        // In den letzten Augenblicken vor einem Einschlag wird sein Ring hell.
        private const float BlastSoonSeconds = 0.6f;

        // Alphawerte der Flächen: lesbar, aber der Boden bleibt zu sehen.
        private const byte FillAlpha = 46;
        private const float RecoveryRingGapPx = 14f;

        private static readonly Rgba Bright = new Rgba(255, 110, 90);
        private static readonly Rgba Dark = new Rgba(170, 62, 52);
        private static readonly Rgba Locked = new Rgba(255, 170, 110);
        private static readonly Rgba ProgressColor = new Rgba(255, 150, 90);
        private static readonly Rgba SweepColor = new Rgba(255, 225, 190);
        private static readonly Rgba CircleRim = new Rgba(230, 95, 40);
        private static readonly Rgba CircleFill = new Rgba(180, 60, 25, FillAlpha);
        private static readonly Rgba BlastCalm = new Rgba(190, 70, 50);
        private static readonly Rgba BlastSoon = new Rgba(255, 120, 60);
        private static readonly Rgba LightningColor = new Rgba(150, 200, 255);
        private static readonly Rgba Recovery = new Rgba(70, 200, 120);
        private static readonly Rgba FriendlyColor = new Rgba(90, 220, 140);

        private readonly ShapePen _pen;
        private readonly WeatherTuning _weather;

        public TelegraphPainter(ShapePen pen, WeatherTuning weather)
        {
            _pen = pen;
            _weather = weather;
        }

        public void Paint(PaintScene scene)
        {
            _pen.Layer = SpriteLayer.GroundMark;
            _pen.Glows = true;
            FloorState floor = scene.Floor;
            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                Npc npc = floor.Npcs[i];
                PaintPlan(scene, npc.Brain.Plan, npc.IsAlly);
                if (npc.BossFight != null && npc.BossFight.Step == BossStep.Recover && scene.Reach.Contains(npc.Pos))
                {
                    _pen.Circle(scene.Canvas, scene.Between(npc.PrevPos, npc.Pos), npc.Radius + RecoveryRingGapPx, RimPx, Recovery);
                }
            }

            for (int i = 0; i < floor.Props.Count; i++)
            {
                Prop prop = floor.Props[i];
                PaintPlan(scene, prop.State.Plan, prop.State.AllyLeft > 0f);
            }

            for (int i = 0; i < floor.Zones.Count; i++)
            {
                Zone zone = floor.Zones[i];
                if (zone.Effect == ZoneEffect.Blast && !zone.Removed && zone.State.FuseLeft > 0f)
                {
                    PaintBlast(scene, zone.Pos, zone.Radius, zone.State.FuseLeft, zone.State.FuseTotal, BlastCalm, BlastSoon);
                }
            }

            if (floor.Weather.LightningLeft > 0f)
            {
                PaintBlast(scene, floor.Weather.LightningPos, _weather.LightningRadiusPx, floor.Weather.LightningLeft,
                    _weather.LightningWarningSeconds, LightningColor, Rgba.White);
            }
        }

        /// <summary>Malt eine Ansage; null und schon abgelaufene malt er nicht.</summary>
        public void PaintPlan(PaintScene scene, AttackPlan plan, bool isFriendly)
        {
            if (plan == null || plan.IsDue || !scene.Reach.Inflate(plan.LengthPx).Contains(plan.Origin))
            {
                return;
            }

            switch (plan.Shape)
            {
                case AttackShape.Line:
                    PaintLine(scene, plan, isFriendly);
                    break;
                case AttackShape.Sector:
                    PaintSector(scene.Canvas, plan, isFriendly);
                    break;
                default:
                    PaintCircle(scene.Canvas, plan, isFriendly);
                    break;
            }
        }

        private static Rgba RimOf(AttackPlan plan, bool isFriendly)
        {
            return isFriendly ? FriendlyColor : plan.IsLocked ? Locked : Rgba.Lerp(Dark, Bright, plan.Progress);
        }

        private void PaintLine(PaintScene scene, AttackPlan plan, bool isFriendly)
        {
            ViewCanvas canvas = scene.Canvas;
            bool isShot = plan.HalfWidthPx < CorridorFromHalfWidthPx;
            float length = isShot ? AimLine.ShownLengthOf(scene.Floor, plan) : plan.LengthPx;
            Vec2 end = plan.Origin + plan.Direction * length;
            Rgba rim = RimOf(plan, isFriendly);
            Rgba dark = isFriendly ? FriendlyColor.Faded(0.45f) : Dark;
            float centerWidth = MathF.Min(RimPx, MathF.Max(1f, plan.HalfWidthPx * 2f));
            _pen.Dashes(canvas, plan.Origin, end, DashPx, centerWidth, plan.Progress, rim, dark);
            if (!isShot)
            {
                Vec2 side = plan.Direction.Perpendicular * plan.HalfWidthPx;
                float angle = plan.Direction.Angle;
                _pen.Line(canvas, plan.Origin + side, end + side, RimPx, rim);
                _pen.Line(canvas, plan.Origin - side, end - side, RimPx, rim);
                _pen.Arc(canvas, end, plan.HalfWidthPx, angle - MathUtil.Pi / 2f, angle + MathUtil.Pi / 2f, RimPx, rim);
                _pen.Arc(canvas, plan.Origin, plan.HalfWidthPx, angle + MathUtil.Pi / 2f, angle + MathUtil.Pi * 1.5f, RimPx, rim);
                return;
            }

            Vec2 back = plan.Direction * -ChevronPx;
            _pen.Line(canvas, end, end + back.Rotate(0.5f), centerWidth, rim);
            _pen.Line(canvas, end, end + back.Rotate(-0.5f), centerWidth, rim);
            if (plan.HalfAngle > ShownSpreadRadians)
            {
                // Der Fächer der größten Streuung: Weiter außen fliegt keine Kugel.
                Rgba faint = rim.Faded(0.45f);
                _pen.Line(canvas, plan.Origin, plan.Origin + plan.Direction.Rotate(plan.HalfAngle) * length, 1f, faint);
                _pen.Line(canvas, plan.Origin, plan.Origin + plan.Direction.Rotate(-plan.HalfAngle) * length, 1f, faint);
            }
        }

        private void PaintSector(ViewCanvas canvas, AttackPlan plan, bool isFriendly)
        {
            Rgba rim = RimOf(plan, isFriendly);
            float middle = plan.Direction.Angle;
            float from = middle - plan.HalfAngle;
            float to = middle + plan.HalfAngle;
            _pen.Arc(canvas, plan.Origin, plan.LengthPx, from, to, RimPx, rim);
            if (plan.HalfAngle < MathUtil.Pi - 0.01f)
            {
                _pen.Line(canvas, plan.Origin, plan.Origin + Vec2.FromAngle(from, plan.LengthPx), RimPx, rim);
                _pen.Line(canvas, plan.Origin, plan.Origin + Vec2.FromAngle(to, plan.LengthPx), RimPx, rim);
            }

            if (plan.Pattern == AttackPattern.Sweep)
            {
                // Die Fläche füllt sich nicht, weil der Schwenk sie nie auf einmal trifft.
                PaintSweep(canvas, plan);
                return;
            }

            float reached = plan.LengthPx * plan.Progress;
            if (reached > 4f)
            {
                _pen.Arc(canvas, plan.Origin, reached, from, to, RimPx, (isFriendly ? FriendlyColor : ProgressColor).Faded(0.7f));
            }
        }

        // Schwenkt der Angriff, leuchtet die Kante, an der er beginnt, und Pfeile zeigen, wohin er dreht.
        private void PaintSweep(ViewCanvas canvas, AttackPlan plan)
        {
            float middle = plan.Direction.Angle;
            float length = MathF.Min(SweepLinePx, plan.LengthPx);
            Vec2 start = Vec2.FromAngle(middle - plan.TurnSign * plan.HalfAngle);
            _pen.Dashes(canvas, plan.Origin, plan.Origin + start * length, DashPx, RimPx * 2f, plan.Progress, SweepColor, Dark);
            for (int i = 0; i < SweepArrows; i++)
            {
                float share = (i + 1f) / (SweepArrows + 1f) * 2f - 1f;
                Vec2 outward = Vec2.FromAngle(middle + plan.TurnSign * plan.HalfAngle * share);
                Vec2 tip = plan.Origin + outward * (length * 0.6f);
                Vec2 back = outward.Perpendicular * (-plan.TurnSign * ChevronPx);
                _pen.Line(canvas, tip, tip + back.Rotate(0.6f), RimPx, SweepColor);
                _pen.Line(canvas, tip, tip + back.Rotate(-0.6f), RimPx, SweepColor);
            }
        }

        private void PaintCircle(ViewCanvas canvas, AttackPlan plan, bool isFriendly)
        {
            Rgba rim = isFriendly ? FriendlyColor : plan.IsLocked ? Locked : CircleRim;
            if (plan.Pattern != AttackPattern.None)
            {
                PaintBullets(canvas, plan, rim);
                return;
            }

            _pen.Disc(canvas, plan.Origin, plan.LengthPx * plan.Progress, isFriendly ? FriendlyColor.Faded(0.18f) : CircleFill);
            _pen.Circle(canvas, plan.Origin, plan.LengthPx, RimPx, rim);
        }

        /// <summary>Kugeln fliegen erst los: Statt der ganzen Reichweite zeigt die Ansage, von wo und wie sie kommen.</summary>
        private void PaintBullets(ViewCanvas canvas, AttackPlan plan, Rgba rim)
        {
            float start = plan.Direction.Angle;
            if (plan.Pattern == AttackPattern.Ring)
            {
                _pen.Circle(canvas, plan.Origin, RingEndPx, RimPx, rim.Faded(0.5f));
                _pen.Circle(canvas, plan.Origin, RingStartPx + (RingEndPx - RingStartPx) * plan.Progress, RimPx, rim);
                return;
            }

            for (int i = 0; i < plan.Arms; i++)
            {
                float angle = start + i * MathUtil.TwoPi / plan.Arms;
                Vec2 end = plan.Origin + Vec2.FromAngle(angle, SpokePx);
                _pen.Dashes(canvas, plan.Origin, end, DashPx, RimPx, plan.Progress, rim, Dark);
                PaintTurn(canvas, plan, angle, SpokePx, rim);
            }
        }

        /// <summary>Bogen mit Spitze: in diese Richtung dreht sich der Strahl weiter.</summary>
        private void PaintTurn(ViewCanvas canvas, AttackPlan plan, float angle, float radius, Rgba rim)
        {
            float end = angle + TurnArcRadians * plan.TurnSign;
            _pen.Arc(canvas, plan.Origin, radius, MathF.Min(angle, end), MathF.Max(angle, end), RimPx, rim);
            Vec2 tip = plan.Origin + Vec2.FromAngle(end, radius);
            Vec2 back = Vec2.FromAngle(end).Perpendicular * (-ChevronPx * plan.TurnSign);
            _pen.Line(canvas, tip, tip + back.Rotate(0.5f), RimPx, rim);
            _pen.Line(canvas, tip, tip + back.Rotate(-0.5f), RimPx, rim);
        }

        private void PaintBlast(PaintScene scene, Vec2 pos, float radius, float left, float total, Rgba calm, Rgba soon)
        {
            if (!scene.Reach.Inflate(radius).Contains(pos))
            {
                return;
            }

            Rgba color = left < BlastSoonSeconds ? soon : calm;
            float progress = total > 0f ? MathUtil.Clamp01(1f - left / total) : 1f;
            _pen.Circle(scene.Canvas, pos, radius, RimPx, color);
            _pen.Circle(scene.Canvas, pos, MathF.Max(3f, radius * progress), RimPx, color.Faded(0.6f));
        }
    }
}
