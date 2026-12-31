using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Malt die Waffe in der Hand in Zielrichtung, mit Rückschlag, und den Bogen eines laufenden Schlags.</summary>
    internal sealed class WeaponInHand
    {
        // Hand vor dem Körper: Abstand waagrecht und senkrecht sowie Höhe über dem Fußpunkt (Maße der Vorlage).
        private const float ReachXPx = 9f;
        private const float ReachYPx = 6f;
        private const float HandAboveFootPx = 22f;
        private const float RecoilYFactor = 0.6f;

        // Die Swingbilder sind etwas breiter als der Bogen selbst.
        private const float SwingArtShare = 0.94f;
        private const float SwingAboveFootPx = 14f;

        private readonly CharacterArt _art;

        public WeaponInHand(CharacterArt art)
        {
            _art = art;
        }

        public void Paint(PaintScene scene, string weapon, ActorLook look, in BodyDraw body, Vec2 aim)
        {
            WeaponPictures pictures = _art.OfWeapon(weapon);
            float progress = look.SwingLeft > 0f ? 1f - look.SwingLeft / ActorLooks.SwingSeconds : 1f;
            if (look.SwingLeft > 0f)
            {
                PaintSwing(scene, look, progress);
                aim = look.SwingDirection.Rotate(look.SwingHalfAngle * (progress * 2f - 1f));
            }

            if (pictures == null || !pictures.Hand.Exists)
            {
                return;
            }

            float kick = look.RecoilLeft / look.RecoilTotal * look.RecoilPx;
            var hand = new Vec2(aim.X * (ReachXPx - kick), aim.Y * (ReachYPx - kick * RecoilYFactor) - HandAboveFootPx);
            scene.Canvas.Add(new SpriteDraw(pictures.Hand, body.Pos + new Vec2(hand.X, hand.Y * body.Scale - body.Lift),
                pictures.HandSize * body.Scale, SpriteLayer.Standing)
            {
                Rotation = aim.Angle, Flip = aim.X < 0f ? SpriteFlip.Vertical : SpriteFlip.None, Color = body.Tint,

                // Wer nach oben schaut, verdeckt die Waffe mit dem Körper.
                SortY = body.SortY + (aim.Y < -0.5f ? -0.02f : 0.02f)
            });
        }

        private void PaintSwing(PaintScene scene, ActorLook look, float progress)
        {
            WeaponPictures pictures = _art.OfWeapon(look.SwingWeapon);
            if (pictures == null || !pictures.Swing.Exists)
            {
                return;
            }

            float scale = look.SwingReach * 2f / (pictures.SwingSize.X * SwingArtShare);
            scene.Canvas.Add(new SpriteDraw(pictures.Swing, look.Pos + new Vec2(0f, -SwingAboveFootPx), pictures.SwingSize * scale,
                SpriteLayer.Effect) { Rotation = look.SwingDirection.Angle, Color = Rgba.White.Faded(1f - progress * progress) });
        }
    }
}
