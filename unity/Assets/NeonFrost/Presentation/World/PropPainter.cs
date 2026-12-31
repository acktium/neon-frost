using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt aufgestellte Dinge in ihrem Zustand: heil, zerstört, abgeschaltet, offen, geplündert; dazu Schlagschatten und
    /// das Rohr der Geschütze. Flaches liegt unter allen Figuren.
    /// </summary>
    internal sealed class PropPainter
    {
        // Die Grundlinie eines Dings liegt so weit unter seinem Mittelpunkt (0,4 Kacheln wie in der Vorlage).
        internal const float BaseBelowCenterPx = 19.2f;

        private const float ShadowHeightPx = 12f;
        private const float ShadowInsetPx = 4f;
        private const float ShadowMinWidthPx = 16f;
        private const float BarrelAboveBasePx = 26f;
        private const float LampAboveBasePx = 34f;
        private const float LampSizePx = 5f;

        // Ohne Strom blinkt der Weihnachtsbaum in diesem Takt.
        private const float TreeBlinksPerSecond = 2f;
        private const string Tree = "xmas_tree";

        // Benutzte Automaten und Kisten wirken stumpfer; ausgeschaltete Geräte dunkel.
        private const float UsedGlow = 0.25f;
        private static readonly Rgba OffTint = new Rgba(150, 150, 165);
        private static readonly Rgba LampHostile = new Rgba(255, 70, 60);
        private static readonly Rgba LampSearching = new Rgba(255, 205, 90);
        private static readonly Rgba LampCalm = new Rgba(90, 235, 140);
        private static readonly Rgba LampOff = new Rgba(90, 90, 100);
        private static readonly Rgba ShadowTint = new Rgba(255, 255, 255, 200);

        private readonly PropArt _art;
        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef _shadow;
        private readonly SpriteRef _dot;
        private readonly SpriteRef _barrelHostile;
        private readonly SpriteRef _barrelAlly;
        private readonly SpriteRef _barrelOff;

        public PropPainter(PropArt art, SpriteCatalog sprites)
        {
            _art = art;
            _sprites = sprites;
            _shadow = sprites.Find("fx/shadow");
            _dot = sprites.Find("fx/spark_3");
            _barrelHostile = sprites.Find("props/turret_barrel_hostile");
            _barrelAlly = sprites.Find("props/turret_barrel_ally");
            _barrelOff = sprites.Find("props/turret_barrel_off");
        }

        public void Paint(PaintScene scene)
        {
            FloorState floor = scene.Floor;
            for (int i = 0; i < floor.Props.Count; i++)
            {
                Prop prop = floor.Props[i];
                if (scene.Reach.Contains(prop.Pos) && !scene.Roofs.Hides(prop.Pos))
                {
                    PaintProp(scene, prop, _art.Of(i));
                }
            }
        }

        /// <summary>Wahr: Das Gerät hat Strom und leuchtet.</summary>
        public static bool IsLit(FloorState floor, Prop prop)
        {
            bool isWaitingElevator = prop.Id == floor.Elevator.PropId && !floor.Elevator.IsOpen;
            return !prop.IsDestroyed && prop.State.IsLit && prop.State.OffLeft <= 0f && !isWaitingElevator;
        }

        private void PaintProp(PaintScene scene, Prop prop, PropLook look)
        {
            SpriteRef sprite = prop.IsDestroyed ? look.Broken : look.Whole;
            if (!sprite.Exists)
            {
                return;
            }

            bool isLit = IsLit(scene.Floor, prop);
            Vec2 foot = look.IsFlat ? prop.Pos : prop.Pos + new Vec2(0f, BaseBelowCenterPx);
            var draw = new SpriteDraw(sprite, foot, _sprites.SizeOf(sprite), SpriteLayer.Standing)
            {
                Rotation = prop.RotationRadians,
                Glow = !isLit ? 0f : (prop.State.IsUsed ? UsedGlow : 1f) * look.GlowStrength * BlinkOf(scene, prop),
                Color = prop.State.OffLeft > 0f ? OffTint : Rgba.White
            };
            if (look.IsFlat || prop.State.IsBodyOpen)
            {
                draw.Layer = SpriteLayer.Decal;
                draw.Color = prop.State.IsBodyOpen && !look.IsFlat ? Rgba.White.Faded(0.35f) : draw.Color;
                scene.Canvas.Add(draw);
                return;
            }

            if (prop.Def.Body != null && prop.Def.Camera == null)
            {
                PaintShadow(scene, prop);
            }

            scene.Canvas.Add(draw);
            if (!prop.IsDestroyed)
            {
                PaintTurret(scene, prop, foot);
                PaintCameraLamp(scene, prop, foot);
            }
        }

        private static float BlinkOf(PaintScene scene, Prop prop)
        {
            bool isOut = prop.Def.Id == Tree && !scene.Floor.Elevator.IsOpen && (int)(scene.Time * TreeBlinksPerSecond) % 2 == 1;
            return isOut ? 0f : 1f;
        }

        private void PaintShadow(PaintScene scene, Prop prop)
        {
            RectF body = prop.Body;
            var center = new Vec2(body.Center.X + 3f, body.Bottom);
            var size = new Vec2(MathF.Max(ShadowMinWidthPx, body.Width - ShadowInsetPx) * 1.35f, ShadowHeightPx * 1.6f);
            scene.Canvas.Add(new SpriteDraw(_shadow, center, size, SpriteLayer.Shadow) { Color = ShadowTint });
        }

        private void PaintTurret(PaintScene scene, Prop prop, Vec2 foot)
        {
            if (prop.Def.Turret == null)
            {
                return;
            }

            bool isOff = prop.State.OffLeft > 0f;
            SpriteRef barrel = isOff ? _barrelOff : prop.State.AllyLeft > 0f ? _barrelAlly : _barrelHostile;
            scene.Canvas.Add(new SpriteDraw(barrel, foot + new Vec2(0f, -BarrelAboveBasePx), _sprites.SizeOf(barrel),
                SpriteLayer.Standing) { Rotation = prop.State.AimRadians, SortY = foot.Y + 0.01f, Glow = isOff ? 0f : 1f });
        }

        private void PaintCameraLamp(PaintScene scene, Prop prop, Vec2 foot)
        {
            if (prop.Def.Camera == null)
            {
                return;
            }

            Rgba color = prop.State.OffLeft > 0f ? LampOff : prop.State.Detection >= 1f ? LampHostile
                : prop.State.Detection > 0f ? LampSearching : LampCalm;
            scene.Canvas.Add(new SpriteDraw(_dot, foot + new Vec2(0f, -LampAboveBasePx), new Vec2(LampSizePx, LampSizePx),
                SpriteLayer.Standing) { SortY = foot.Y + 0.01f, Color = color });
        }
    }
}
