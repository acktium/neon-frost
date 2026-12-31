using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt, was zu den Klon-Tanks gehört: die Gestalt, die in jedem heilen Tank schwebt, den grünen Ring, wo gleich ein
    /// Klon aussteigt, und das ruhige rote Warnlicht am ersten zerbrochenen Tank.
    /// </summary>
    internal sealed class OutbreakPainter
    {
        // Die Gestalt im Tank: kleiner als eine Figur, durchscheinend, leicht auf und ab.
        private const float FloatingScale = 0.5f;
        private const float FloatingStrength = 0.6f;
        private const float FloatingUpPx = 5f;
        private const float SwayPx = 2f;
        private const float SwayPerSecond = 1.7f;

        // Knapp vor dem Tank einsortiert, sonst verdeckt ihn sein Glas.
        private const float InFrontOfTank = 0.01f;
        private const float RingPx = 2.5f;
        private const float RingFromPx = 26f;
        private const float RingGrowsPx = 30f;
        private const float BubblesPerSecond = 7f;

        // Wenige weiche Pulse statt Flackern (W-10).
        private const float SecondsPerPulse = 1.25f;
        private const float PulseSeconds = 0.8f;
        private const float PulseRadiusPx = 360f;
        private const float PulseIntensity = 0.6f;
        private static readonly Rgba Slime = new Rgba(120, 255, 170);
        private static readonly Rgba RingColor = new Rgba(90, 220, 120);
        private static readonly Rgba Warning = new Rgba(255, 60, 50);

        private readonly OutbreakTuning _tuning;
        private readonly WorldEffects _effects;
        private readonly ShapePen _pen;
        private readonly SpriteRef _figure;
        private readonly Vec2 _figureSize;

        public OutbreakPainter(ContentDb content, SpriteCatalog sprites, CharacterArt art, WorldEffects effects)
        {
            _tuning = content.Tuning.Outbreak;
            _effects = effects;
            _pen = new ShapePen(sprites) { Layer = SpriteLayer.GroundMark, Glows = true };
            CharacterPictures pictures = art.Of(content.Enemies[_tuning.Clone].Characters[0]);
            _figure = pictures.Frame(new Vec2(0f, 1f), 0);
            _figureSize = pictures.Size * FloatingScale;
        }

        /// <summary>Setzt Blasen und Lichtpulse; einmal je Bild, egal wie viele Ansichten.</summary>
        public void Update(FloorState floor, float deltaSeconds)
        {
            OutbreakState outbreak = floor.Outbreak;
            for (int i = 0; i < outbreak.Hatching.Count; i++)
            {
                if (_effects.Particles.Random.Chance(BubblesPerSecond * deltaSeconds))
                {
                    Vec2 pos = outbreak.Hatching[i].Pos - new Vec2(0f, 14f);
                    _effects.Particles.Spray(pos, -MathUtil.Pi / 2f, 0.5f, 1, 40f, 0.8f, 4f, Slime);
                }
            }

            float before = outbreak.WarningLeft + deltaSeconds;
            if (outbreak.WarningLeft > 0f && MathF.Floor(before / SecondsPerPulse) > MathF.Floor(outbreak.WarningLeft / SecondsPerPulse))
            {
                _effects.Lights.Add(new Flash
                {
                    From = outbreak.Center - new Vec2(0f, 30f), Size = PulseRadiusPx, Intensity = PulseIntensity, Color = Warning,
                    Life = PulseSeconds
                });
            }
        }

        public void Paint(PaintScene scene)
        {
            OutbreakState outbreak = scene.Floor.Outbreak;
            for (int i = 0; i < outbreak.Hatching.Count; i++)
            {
                HatchingClone clone = outbreak.Hatching[i];
                if (scene.Reach.Contains(clone.Pos))
                {
                    float progress = MathUtil.Clamp01(1f - clone.Left / clone.Total);
                    _pen.Circle(scene.Canvas, clone.Pos, RingFromPx + RingGrowsPx * progress, RingPx, RingColor);
                }
            }

            for (int i = 0; i < outbreak.Tanks.Count; i++)
            {
                Prop tank = scene.Floor.FindProp(outbreak.Tanks[i]);
                if (!tank.IsDestroyed && scene.Reach.Contains(tank.Pos))
                {
                    PaintFigure(scene, tank.Pos);
                }
            }
        }

        private void PaintFigure(PaintScene scene, Vec2 tank)
        {
            float sway = MathF.Sin(scene.Time * SwayPerSecond + tank.X) * SwayPx;
            float ground = tank.Y + PropPainter.BaseBelowCenterPx;
            var foot = new Vec2(tank.X, tank.Y + FloatingUpPx + sway);
            scene.Canvas.Add(new SpriteDraw(_figure, foot, _figureSize, SpriteLayer.Standing)
            {
                SortY = ground + InFrontOfTank, Color = Rgba.White.Faded(FloatingStrength), Glow = 0f
            });
        }
    }
}
