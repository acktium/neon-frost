using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Camera
{
    /// <summary>Trägt, was die Kamera über einen Bruder wissen muss.</summary>
    public struct CameraSubject
    {
        /// <summary>Fußpunkt in Weltpixeln.</summary>
        public Vec2 Position;

        /// <summary>Weltpixel je Sekunde.</summary>
        public Vec2 Velocity;

        /// <summary>Zielrichtung, Länge 1; Null heißt: kein Vorausblick.</summary>
        public Vec2 AimDirection;
    }

    /// <summary>Trägt, was die Kamera in einem Bild wissen muss.</summary>
    public struct CameraInput
    {
        public CameraSubject First;
        public CameraSubject Second;
        public bool BossFight;

        /// <summary>Von den Brüdern gewählter Zoom.</summary>
        public float ChosenZoom;

        /// <summary>Weltrechteck, an dem die Kamera anhält; die kleinen Ränder aus CameraRules kommen dazu.</summary>
        public RectF MapBounds;
    }

    /// <summary>
    /// Führt Zoom und Kameramitten und füllt daraus die Ansichten des FramePlan. Beim Teilen beginnt jede Hälfte mit genau
    /// ihrem Teil des gemeinsamen Bildes und gleitet dann zu ihrem Bruder.
    /// </summary>
    public sealed class CameraDirector
    {
        private const float ReferenceRate = 60f;
        private const float ZoomSnap = 0.0005f;

        private readonly CameraRules _rules;
        private readonly SplitDirector _split;
        private readonly Vec2[] _ownCenters = new Vec2[2];
        private readonly Vec2[] _halfCenters = new Vec2[2];
        private bool _snap = true;
        private float _zoom;
        private float _splitZoom;
        private float _chosenZoom;
        private float _keySecondsLeft;
        private float _shownZoom = 1f;
        private Vec2 _sharedCenter;
        private Vec2 _shownSharedCenter;

        public CameraDirector(CameraRules rules, SplitDirector split)
        {
            _rules = rules;
            _split = split;
        }

        public CameraShake Shake { get; } = new CameraShake();

        /// <summary>Neue Ebene oder Teleport beider: Das nächste Bild steht sofort richtig, ohne Fahrt.</summary>
        public void Reset()
        {
            _snap = true;
        }

        public void Update(in CameraInput input, SplitOptions options, float realDeltaSeconds)
        {
            float delta = MathUtil.Clamp(realDeltaSeconds, 0f, _rules.MaxDeltaSeconds);
            if (_snap)
            {
                _split.Reset(options);
                Shake.Clear();
            }

            Shake.Update(delta);
            UpdateZoom(input, options, delta);
            Vec2 logical = new Vec2(ViewPlan.LogicalWidth, ViewPlan.LogicalHeight);
            Vec2 sharedTarget = SharedTarget(input);
            if (_snap)
            {
                _sharedCenter = sharedTarget;
            }

            _split.Update(ToSplitInput(input, options, logical), options, delta);
            float blend = _split.Blend;
            _shownZoom = MathUtil.Lerp(_zoom, MathF.Min(_zoom, _splitZoom), blend);
            Vec2 fullView = logical / _shownZoom;

            FollowShared(sharedTarget, delta);
            FollowOwn(0, input.First, options, delta);
            FollowOwn(1, input.Second, options, delta);
            _shownSharedCenter = ClampToMap(_sharedCenter, fullView, input.MapBounds);
            UpdateHalves(fullView, input.MapBounds, blend);
            _snap = false;
        }

        /// <summary>Schreibt Ansichten, Übergang und Trennlinie; Bilder, Lichter und Umgebungslicht fügen andere hinzu.</summary>
        public void Fill(FramePlan plan)
        {
            bool halves = _split.ShowsHalves;
            plan.ViewCount = halves ? 2 : 1;
            plan.SplitBlend = _split.Blend;
            plan.Divider = new DividerLine
            {
                Vertical = _split.Axis == SplitAxis.SideBySide, Origin = _split.DividerOrigin, Growth = _split.Progress
            };

            if (!halves)
            {
                FillView(plan.View(0), new RectF(0f, 0f, 1f, 1f), _shownSharedCenter, ViewPlan.BothBrothers);
                return;
            }

            for (int half = 0; half < _halfCenters.Length; half++)
            {
                RectF screen = _split.Axis == SplitAxis.SideBySide
                    ? new RectF(half * 0.5f, 0f, 0.5f, 1f)
                    : new RectF(0f, half * 0.5f, 1f, 0.5f);
                FillView(plan.View(half), screen, _halfCenters[half], _split.BrotherOfHalf(half));
            }
        }

        private void FillView(ViewPlan view, RectF screen, Vec2 center, int brother)
        {
            view.Screen = screen;
            view.Center = center;
            view.Zoom = _shownZoom;
            view.Brother = brother;
            view.ShakeOffset = Shake.Offset / _shownZoom;
        }

        private void UpdateZoom(in CameraInput input, SplitOptions options, float delta)
        {
            float chosen = _rules.ClampZoom(input.ChosenZoom);
            if (chosen != _chosenZoom)
            {
                _chosenZoom = chosen;
                _keySecondsLeft = _rules.ZoomKeySeconds;
            }

            _keySecondsLeft = MathF.Max(0f, _keySecondsLeft - delta);
            float target = chosen;
            bool opens = OpensZoom(input.BossFight, options.Mode);
            if (opens && !_split.WantsSplit)
            {
                float width = MathF.Max(1f, MathF.Abs(input.First.Position.X - input.Second.Position.X));
                float height = MathF.Max(1f, MathF.Abs(input.First.Position.Y - input.Second.Position.Y));
                float fit = MathF.Min(
                    ViewPlan.LogicalWidth * _rules.FitWidth / width, ViewPlan.LogicalHeight * _rules.FitHeight / height);
                target = MathF.Min(chosen, _rules.ClampZoom(fit));
            }

            float splitTarget = _rules.ZoomOut(chosen, options.ZoomStepsOut);
            float rate = _keySecondsLeft > 0f ? _rules.ZoomRateAfterKey : opens ? _rules.ZoomOpenRate : _rules.ZoomRate;
            float share = _snap ? 1f : 1f - MathF.Exp(-rate * delta);
            _zoom = Ease(_zoom, target, share);
            _splitZoom = _split.ShowsHalves ? Ease(_splitZoom, splitTarget, share) : splitTarget;
        }

        private static bool OpensZoom(bool bossFight, SplitMode mode)
        {
            return mode == SplitMode.Never || (mode == SplitMode.Auto && bossFight);
        }

        private static float Ease(float current, float target, float share)
        {
            float next = MathUtil.Lerp(current, target, share);
            return MathF.Abs(next - target) < ZoomSnap ? target : next;
        }

        private SplitInput ToSplitInput(in CameraInput input, SplitOptions options, Vec2 logical)
        {
            // Im Bosskampf zählt der weiteste Blick, denn dorthin öffnet der Zoom, bevor geteilt wird.
            bool widest = input.BossFight && options.Mode == SplitMode.Auto;
            var lift = new Vec2(0f, -_rules.Lift);
            return new SplitInput
            {
                FirstPosition = input.First.Position + lift,
                SecondPosition = input.Second.Position + lift,
                BossFight = input.BossFight,
                ViewSize = logical / (widest ? _rules.ZoomSteps[0] : _zoom),
                SharedCenter = _sharedCenter
            };
        }

        private Vec2 SharedTarget(in CameraInput input)
        {
            Vec2 middle = (input.First.Position + input.Second.Position) * 0.5f;
            Vec2 velocity = (input.First.Velocity + input.Second.Velocity) * 0.5f;
            float leadX = MathUtil.Clamp(velocity.X * _rules.LeadSecondsX, -_rules.LeadMaxX, _rules.LeadMaxX);
            float leadY = MathUtil.Clamp(velocity.Y * _rules.LeadSecondsY, -_rules.LeadMaxY, _rules.LeadMaxY);
            return middle + new Vec2(leadX, leadY - _rules.Lift);
        }

        private void FollowShared(Vec2 target, float delta)
        {
            float distance = Vec2.Distance(_sharedCenter, target);
            float calm = MathUtil.Clamp(distance / _rules.CalmDistance, _rules.CalmMinFactor, 1f);
            float share = 1f - MathF.Pow(_rules.SharedKeep, delta * ReferenceRate * calm);
            _sharedCenter = Vec2.Lerp(_sharedCenter, target, share);
        }

        private void FollowOwn(int brother, in CameraSubject subject, SplitOptions options, float delta)
        {
            Vec2 body = subject.Position + new Vec2(0f, -_rules.Lift);
            if (!_split.ShowsHalves)
            {
                _ownCenters[brother] = body;
                return;
            }

            Vec2 target = body + subject.AimDirection.ClampLength(1f) * _rules.AimLead;
            float share = _snap ? 1f : 1f - MathF.Pow(_rules.OwnKeep(options.Blend), delta * ReferenceRate);
            _ownCenters[brother] = Vec2.Lerp(_ownCenters[brother], target, share);
        }

        private void UpdateHalves(Vec2 fullView, RectF map, float blend)
        {
            bool sideBySide = _split.Axis == SplitAxis.SideBySide;
            Vec2 halfView = sideBySide ? new Vec2(fullView.X * 0.5f, fullView.Y) : new Vec2(fullView.X, fullView.Y * 0.5f);
            Vec2 toSecondHalf = sideBySide ? new Vec2(halfView.X * 0.5f, 0f) : new Vec2(0f, halfView.Y * 0.5f);
            for (int half = 0; half < _halfCenters.Length; half++)
            {
                Vec2 partOfShared = _shownSharedCenter + (half == 0 ? -toSecondHalf : toSecondHalf);
                Vec2 own = ClampToMap(_ownCenters[_split.BrotherOfHalf(half)], halfView, map);
                _halfCenters[half] = Vec2.Lerp(partOfShared, own, blend);
            }
        }

        private Vec2 ClampToMap(Vec2 center, Vec2 view, RectF map)
        {
            float side = _rules.MarginSide / _shownZoom;
            float top = _rules.MarginTop / _shownZoom;
            float bottom = _rules.MarginBottom / _shownZoom;
            return new Vec2(
                ClampAxis(center.X, view.X, map.Left - side, map.Right + side),
                ClampAxis(center.Y, view.Y, map.Top - top, map.Bottom + bottom));
        }

        // Ist die Karte kleiner als das Bild, steht sie in der Mitte.
        private static float ClampAxis(float center, float view, float low, float high)
        {
            float min = low + view * 0.5f;
            float max = high - view * 0.5f;
            return min <= max ? MathUtil.Clamp(center, min, max) : (low + high) * 0.5f;
        }
    }
}
