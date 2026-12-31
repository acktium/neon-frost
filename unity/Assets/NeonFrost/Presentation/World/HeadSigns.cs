using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt die Zeichen über dem Kopf: Ausrufezeichen beim Entdecken und beim Hilferuf, Fragezeichen bei Verdacht und Suche.
    /// Um Ruf und Suche läuft ein Ring ab; ist er leer, geht der Funkspruch raus oder die Suche endet.
    /// </summary>
    internal sealed class HeadSigns
    {
        private const float SignAboveHeadPx = 14f;
        private const float SignSizePx = 20f;
        private const float RingRadiusPx = 14f;
        private const float RingPx = 2.5f;

        private static readonly Rgba CallColor = new Rgba(255, 90, 80);
        private static readonly Rgba SearchColor = new Rgba(255, 210, 90);
        private static readonly Rgba RingBack = new Rgba(20, 20, 32, 170);

        private readonly SpriteRef _alert;
        private readonly SpriteRef _question;
        private readonly ShapePen _pen;

        public HeadSigns(SpriteCatalog sprites)
        {
            _alert = sprites.Find("icons/marker_alert");
            _question = sprites.Find("icons/marker_question");
            _pen = new ShapePen(sprites) { Layer = SpriteLayer.Overhead };
        }

        /// <summary>Höhe des Zeichens über dem Fußpunkt.</summary>
        public static float HeightOf(CharacterPictures pictures, float scale)
        {
            return (pictures.Anchor.Y - pictures.Def.HeadY) * scale + SignAboveHeadPx;
        }

        public void Paint(PaintScene scene, Npc npc, ActorLook look, CharacterPictures pictures)
        {
            if (npc.IsAlly || !npc.IsStanding)
            {
                return;
            }

            NpcBrainState brain = npc.Brain;
            Vec2 at = look.Pos - new Vec2(0f, HeightOf(pictures, look.Scale) + (npc.IsFlying ? ActorPainter.HoverPx : 0f));
            if (brain.CallLeft > 0f)
            {
                Sign(scene, _alert, at, 1f);
                Ring(scene, at, brain.CallLeft / look.CallTotal, CallColor);
            }
            else if (look.AlertLeft > 0f)
            {
                Sign(scene, _alert, at, 1f);
            }
            else if (brain.Mood == NpcMood.Search && brain.MoodLeft > 0f)
            {
                Sign(scene, _question, at, 1f);
                Ring(scene, at, brain.MoodLeft / look.SearchTotal, SearchColor);
            }
            else if (brain.Suspicion > 0f && brain.Mood != NpcMood.Combat)
            {
                Sign(scene, _question, at, 0.35f + 0.65f * MathUtil.Clamp01(brain.Suspicion));
            }
        }

        private static void Sign(PaintScene scene, SpriteRef sprite, Vec2 at, float strength)
        {
            scene.Canvas.Add(new SpriteDraw(sprite, at, new Vec2(SignSizePx, SignSizePx), SpriteLayer.Overhead)
            {
                Color = Rgba.White.Faded(strength)
            });
        }

        // Läuft wie eine Uhr von oben ab.
        private void Ring(PaintScene scene, Vec2 at, float share, Rgba color)
        {
            const float Top = -MathF.PI / 2f;
            _pen.Circle(scene.Canvas, at, RingRadiusPx, RingPx, RingBack);
            float left = MathUtil.Clamp01(share);
            if (left > 0.01f)
            {
                _pen.Arc(scene.Canvas, at, RingRadiusPx, Top, Top + MathUtil.TwoPi * left, RingPx, color);
            }
        }
    }
}
