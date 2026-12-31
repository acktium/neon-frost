using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt über Köpfe, was im Kampf zählt: die Zahl jedes Bruders und bei Verletzten einen kleinen Lebensbalken. Unverletzte
    /// zeigen nichts, damit das Bild ruhig bleibt; den Balken eines Bosses zeigt das HUD.
    /// </summary>
    internal sealed class HeadBars
    {
        private const float WidthPx = 30f;
        private const float HeightPx = 4f;
        private const float FramePx = 1f;
        private const float ShieldHeightPx = 2f;
        private const float AboveHeadPx = 3f;
        private const float BadgePx = 17f;
        private const float BadgeAboveHeadPx = 17f;
        private const float BadgeAlpha = 0.92f;

        private static readonly Rgba Back = new Rgba(0, 0, 0, 180);
        private static readonly Rgba Hostile = new Rgba(255, 70, 70);
        private static readonly Rgba Friendly = new Rgba(90, 255, 140);
        private static readonly Rgba Shield = new Rgba(110, 170, 255);

        private readonly CharacterArt _art;
        private readonly ActorLooks _looks;
        private readonly SpriteRef _dot;
        private readonly SpriteRef _first;
        private readonly SpriteRef _second;
        private readonly SpriteRef _downed;

        public HeadBars(SpriteCatalog sprites, CharacterArt art, ActorLooks looks)
        {
            _art = art;
            _looks = looks;
            _dot = sprites.Find("fx/spark_2");
            _first = sprites.Find("icons/marker_p1");
            _second = sprites.Find("icons/marker_p2");
            _downed = sprites.Find("icons/marker_downed");
        }

        public void Paint(PaintScene scene)
        {
            FloorState floor = scene.Floor;
            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                Npc npc = floor.Npcs[i];
                ActorLook look = _looks.Find(npc.Id);
                bool isHurt = npc.Health < npc.MaxHealth || npc.MaxShield > 0f && npc.Shield < npc.MaxShield;
                if (look != null && npc.IsStanding && !npc.IsBoss && isHurt && scene.Reach.Contains(look.Pos)
                    && !scene.Roofs.Hides(look.Pos))
                {
                    PaintBar(scene, npc, Head(look) - new Vec2(0f, AboveHeadPx + (npc.IsFlying ? ActorPainter.HoverPx : 0f)));
                }
            }

            for (int i = 0; i < floor.Players.Count; i++)
            {
                Player player = floor.Players[i];
                ActorLook look = _looks.Find(player.Id);
                if (look != null && !player.IsHidden && scene.Reach.Contains(look.Pos))
                {
                    SpriteRef badge = player.IsDowned ? _downed : player.Brother == BrotherId.Big ? _first : _second;
                    scene.Canvas.Add(new SpriteDraw(badge, Head(look) - new Vec2(0f, BadgeAboveHeadPx), new Vec2(BadgePx, BadgePx),
                        SpriteLayer.Overhead) { Color = Rgba.White.Faded(BadgeAlpha) });
                }
            }
        }

        private Vec2 Head(ActorLook look)
        {
            CharacterPictures pictures = _art.Of(look.Character);
            return look.Pos - new Vec2(0f, (pictures.Anchor.Y - pictures.Def.HeadY) * look.Scale);
        }

        private void PaintBar(PaintScene scene, Npc npc, Vec2 at)
        {
            Strip(scene, at, WidthPx + FramePx * 2f, HeightPx + FramePx * 2f, 1f, Back);
            Strip(scene, at, WidthPx, HeightPx, npc.HealthFraction, npc.IsAlly ? Friendly : Hostile);
            if (npc.MaxShield > 0f && npc.Shield > 0f)
            {
                Strip(scene, at - new Vec2(0f, HeightPx), WidthPx, ShieldHeightPx, npc.Shield / npc.MaxShield, Shield);
            }
        }

        // Ein Balkenstück, von links gefüllt; at ist die Mitte des ganzen Balkens.
        private void Strip(PaintScene scene, Vec2 at, float width, float height, float share, Rgba color)
        {
            float filled = width * MathUtil.Clamp01(share);
            Vec2 middle = at - new Vec2((width - filled) * 0.5f, 0f);
            scene.Canvas.Add(new SpriteDraw(_dot, middle, new Vec2(filled, height), SpriteLayer.Overhead) { Color = color });
        }
    }
}
