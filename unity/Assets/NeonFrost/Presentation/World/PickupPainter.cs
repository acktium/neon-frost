using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Malt Funde: das Bild schwebt leicht über seinem Schatten; Ware mit Preis liegt ruhig auf dem Sockel.</summary>
    internal sealed class PickupPainter
    {
        private const float LiftPx = 14f;
        private const float BobPx = 3f;
        private const float IconPx = 22f;
        private const float SortAheadPx = 6f;

        // Ware liegt auf dem Sockel, also höher als ein Fund am Boden.
        private const float PedestalPx = 16f;

        private static readonly Vec2 ShadowSize = new Vec2(24f, 10f);
        private static readonly Rgba GlowColor = new Rgba(120, 200, 255, 70);

        private readonly ContentDb _content;
        private readonly SpriteCatalog _sprites;
        private readonly SpriteRef _shadow;
        private readonly SpriteRef _glow;
        private readonly Dictionary<string, SpriteRef> _icons = new Dictionary<string, SpriteRef>(StringComparer.Ordinal);

        public PickupPainter(ContentDb content, SpriteCatalog sprites)
        {
            _content = content;
            _sprites = sprites;
            _shadow = sprites.Find("fx/shadow");
            _glow = sprites.Find("fx/light_radial");
        }

        public void Paint(PaintScene scene)
        {
            for (int i = 0; i < scene.Floor.Pickups.Count; i++)
            {
                Pickup pickup = scene.Floor.Pickups[i];
                Vec2 pos = scene.Between(pickup.PrevPos, pickup.Pos);
                if (pickup.Removed || !scene.Reach.Contains(pos) || scene.Roofs.Hides(pos))
                {
                    continue;
                }

                bool isGoods = pickup.PriceCredits > 0;
                float lift = isGoods ? PedestalPx : LiftPx + MathF.Sin(scene.Time * 3.5f + pickup.Id) * BobPx;
                SpriteRef icon = IconOf(pickup);
                Vec2 size = _sprites.SizeOf(icon);
                size *= MathF.Min(1f, IconPx / MathF.Max(size.X, size.Y));
                scene.Canvas.Add(new SpriteDraw(_shadow, pos, ShadowSize, SpriteLayer.Shadow));
                Vec2 center = pos + new Vec2(0f, -lift - size.Y * 0.5f);
                float sortY = pos.Y + (isGoods ? BasePx : SortAheadPx);
                scene.Canvas.Add(new SpriteDraw(_glow, center, new Vec2(IconPx * 2f, IconPx * 2f), SpriteLayer.Standing)
                {
                    SortY = sortY, Color = GlowColor
                });
                scene.Canvas.Add(new SpriteDraw(icon, center, size, SpriteLayer.Standing) { SortY = sortY + 0.01f });
            }
        }

        // Ware muss vor ihrem Sockel liegen; dessen Grundlinie ist 19,2 px tiefer.
        private const float BasePx = 20f;

        private SpriteRef IconOf(Pickup pickup)
        {
            string key = pickup.Item == PickupKeys.Mod && pickup.Mod.Length > 0 ? pickup.Mod : pickup.Item;
            if (!_icons.TryGetValue(key, out SpriteRef icon))
            {
                string name = _content.Mods.Contains(key) ? _content.Mods[key].Icon
                    : _content.Weapons.Contains(key) ? _content.Weapons[key].Icon
                    : _content.Items.Contains(key) ? _content.Items[key].Icon : "icons/" + key;
                icon = _sprites.FindOrMissing(name);
                _icons.Add(key, icon);
            }

            return icon;
        }
    }
}
