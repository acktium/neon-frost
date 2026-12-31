using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Malt fahrende Fahrzeuge: Schatten, Wagen in Fahrtrichtung, ruhig wechselndes Blaulicht und Scheinwerfer.</summary>
    internal sealed class VehiclePainter
    {
        // Das Bild sitzt etwas über dem Boden, der Schatten etwas darunter.
        private const float LiftPx = 6f;
        private const float ShadowDropPx = 4f;
        private const float ShadowFactor = 1.12f;

        // Ruhiges Blaulicht statt Stroboskop (W-10).
        private const float BeaconPerSecond = 1.2f;
        private const float BeaconAheadPx = 6f;
        private const float BeaconSidePx = 10f;
        private const float BeaconPx = 14f;
        private const float BeaconLightPx = 120f;
        private const float BeaconIntensity = 0.55f;
        private const float HeadlightAheadPx = 95f;
        private const float HeadlightPx = 110f;
        private const float HeadlightIntensity = 0.4f;
        private const float MovingSpeed = 5f;

        private static readonly Rgba Red = new Rgba(255, 40, 40);
        private static readonly Rgba Blue = new Rgba(60, 90, 255);
        private static readonly Rgba Headlight = new Rgba(255, 236, 190);

        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef _shadow;
        private readonly SpriteRef _glow;

        public VehiclePainter(SpriteCatalog sprites)
        {
            _sprites = sprites;
            _shadow = sprites.Find("fx/shadow");
            _glow = sprites.Find("fx/light_radial");
        }

        public void Paint(PaintScene scene, ViewPlan view)
        {
            for (int i = 0; i < scene.Floor.Traffic.Vehicles.Count; i++)
            {
                Vehicle vehicle = scene.Floor.Traffic.Vehicles[i];

                // Während eines Trefferstopps steht alles; dann gäbe das Blenden zwischen zwei Schritten ein Zittern.
                float alpha = scene.Floor.HitStop.Left > 0f ? 1f : scene.Alpha;
                Vec2 pos = vehicle.Lane.At(MathUtil.Lerp(vehicle.PrevAlong, vehicle.Along, alpha), vehicle.Side);
                if (scene.Reach.Contains(pos))
                {
                    Paint(scene, view, vehicle, pos);
                }
            }
        }

        private void Paint(PaintScene scene, ViewPlan view, Vehicle vehicle, Vec2 pos)
        {
            SpriteRef picture = _sprites.Find("props/vehicle_" + vehicle.Kind);
            Vec2 size = _sprites.SizeOf(picture);
            float angle = vehicle.Heading.Angle;
            Vec2 ground = vehicle.Lane.IsHorizontal ? size : new Vec2(size.Y, size.X);
            scene.Canvas.Add(new SpriteDraw(_shadow, pos + new Vec2(0f, ShadowDropPx), ground * ShadowFactor, SpriteLayer.Shadow));

            // Nach links gespiegelt statt gedreht: So bleibt das Licht auf dem Dach oben.
            bool isLeft = vehicle.Lane.IsHorizontal && vehicle.Direction < 0;
            Vec2 middle = pos + new Vec2(0f, -LiftPx);
            scene.Canvas.Add(new SpriteDraw(picture, middle, size, SpriteLayer.Standing)
            {
                SortY = pos.Y + ground.Y * 0.5f, Rotation = isLeft ? 0f : angle, Flip = isLeft ? SpriteFlip.Horizontal : SpriteFlip.None
            });
            PaintBeacon(scene, view, vehicle, middle);
            if (vehicle.SpeedPxPerSecond > MovingSpeed)
            {
                view.Lights.Add(new LightDraw(middle + vehicle.Heading * HeadlightAheadPx, HeadlightPx, Headlight, HeadlightIntensity));
            }
        }

        private void PaintBeacon(PaintScene scene, ViewPlan view, Vehicle vehicle, Vec2 middle)
        {
            bool isRed = MathF.Sin(scene.Time * MathUtil.TwoPi * BeaconPerSecond) > 0f;
            var across = new Vec2(-vehicle.Heading.Y, vehicle.Heading.X);
            Vec2 lamp = middle + vehicle.Heading * BeaconAheadPx + across * (isRed ? BeaconSidePx : -BeaconSidePx);
            Rgba color = isRed ? Red : Blue;
            scene.Canvas.Add(new SpriteDraw(_glow, lamp, new Vec2(BeaconPx, BeaconPx) * 2f, SpriteLayer.Overhead)
            {
                Color = color, Glow = 1f
            });
            view.Lights.Add(new LightDraw(lamp, BeaconLightPx, color, BeaconIntensity));
        }
    }
}
