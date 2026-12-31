using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt, woran man eine Figur erkennt: Ring in Bruderfarbe, Ringe für Verbündete, Elite, Psycho und Zielperson,
    /// Zustände (Eis, Feuer, Betäubung). Warnzeichen über dem Kopf malt HeadSigns.
    /// </summary>
    internal sealed class ActorMarks
    {
        private const float RingFlatten = 0.43f;
        private const float RingRadiusFactor = 1.35f;
        private const float RingPx = 1.6f;

        // Der Bruderring ist dezent: Er soll helfen, nicht leuchten.
        private const float BrotherRingAlpha = 0.5f;
        private const float DownedPulsePerSecond = 1.2f;
        private const float DownedRingPx = 26f;
        private const int StunDots = 3;

        private static readonly Rgba AllyRing = new Rgba(80, 230, 140);
        private static readonly Rgba TargetRing = new Rgba(255, 220, 90);
        private static readonly Rgba PsychoRing = new Rgba(235, 60, 70);
        private static readonly Rgba DownedRing = new Rgba(255, 60, 60);
        private static readonly Rgba StunColor = new Rgba(255, 235, 120);
        private static readonly Rgba SleepColor = new Rgba(150, 170, 255);

        private readonly ContentDb _content;
        private readonly SpriteRef _ring;
        private readonly SpriteRef _ice;
        private readonly FlamePen _flame;
        private readonly SpriteRef _dot;
        private readonly Vec2 _iceSize;

        public ActorMarks(ContentDb content, SpriteCatalog sprites)
        {
            _content = content;
            _ring = sprites.Find("fx/ring");
            _ice = sprites.Find("fx/ice_block");
            _flame = new FlamePen(sprites);
            _dot = sprites.Find("fx/spark_3");
            _iceSize = sprites.SizeOf(_ice);
        }

        public void PaintPlayerRing(PaintScene scene, Player player, Vec2 pos)
        {
            if (!player.IsDowned)
            {
                Ring(scene, pos, player.Radius * RingRadiusFactor, BrotherColors.Of(player.Brother).Faded(BrotherRingAlpha));
                return;
            }

            float pulse = 0.5f + 0.5f * MathF.Sin(scene.Time * MathUtil.TwoPi * DownedPulsePerSecond);
            Ring(scene, pos, DownedRingPx + pulse * 5f, DownedRing.Faded(0.55f + pulse * 0.45f));
            Ring(scene, pos, DownedRingPx - 5f, BrotherColors.Of(player.Brother).Faded(0.8f));
        }

        public void PaintNpcRing(PaintScene scene, Npc npc, Vec2 pos)
        {
            float radius = npc.Radius * RingRadiusFactor;
            if (npc.IsAlly)
            {
                Ring(scene, pos, radius, AllyRing.Faded(0.7f));
                return;
            }

            if (npc.Origin != null && npc.Origin.Role == SpawnRole.Target)
            {
                Ring(scene, pos, radius + 3f, TargetRing.Faded(0.7f));
            }

            if (npc.Faction == Faction.Psycho && !npc.IsBoss)
            {
                Ring(scene, pos, radius, PsychoRing.Faded(0.6f));
            }

            for (int i = 0; i < npc.Affixes.Count; i++)
            {
                ColorRgb color = _content.Affixes[npc.Affixes[i]].Color;
                Ring(scene, pos, radius + 3f * (i + 1), new Rgba(color.R, color.G, color.B, 200));
            }
        }

        public void PaintStatus(PaintScene scene, Actor actor, ActorLook look, in BodyDraw body)
        {
            StatusState status = actor.Status;
            if (status.Has(StatusKind.Frozen))
            {
                Vec2 size = _iceSize * MathF.Max(0.6f, actor.Radius / 13f);
                scene.Canvas.Add(new SpriteDraw(_ice, look.Pos, size, SpriteLayer.Standing)
                {
                    SortY = body.SortY + 0.03f, Color = Rgba.White.Faded(0.8f)
                });
            }

            if (status.Has(StatusKind.Burning))
            {
                Flames(scene, look, body);
            }

            if (status.Has(StatusKind.Stunned) || status.Has(StatusKind.Asleep))
            {
                bool sleeps = status.Has(StatusKind.Asleep);
                Vec2 center = look.Pos + new Vec2(0f, -50f * body.Scale - body.Lift);
                for (int i = 0; i < StunDots; i++)
                {
                    float angle = scene.Time * (sleeps ? 1.2f : 4f) + i * MathUtil.TwoPi / StunDots;
                    scene.Canvas.Add(new SpriteDraw(_dot, center + new Vec2(MathF.Cos(angle) * 10f, MathF.Sin(angle) * 4f),
                        new Vec2(3f, 3f), SpriteLayer.Overhead) { Color = sleeps ? SleepColor : StunColor });
                }
            }
        }

        private void Flames(PaintScene scene, ActorLook look, in BodyDraw body)
        {
            for (int i = 0; i < 3; i++)
            {
                var foot = look.Pos + new Vec2((i - 1) * 8f, -6f - (i == 1 ? 14f : 0f) - body.Lift);
                _flame.Paint(scene.Canvas, foot, scene.Time * 1.7f + i * 0.37f + look.Id * 0.13f, 0.9f, 0.9f, body.SortY + 0.03f);
            }
        }

        private void Ring(PaintScene scene, Vec2 pos, float radius, Rgba color)
        {
            // Das Ringbild ist 129 Pixel breit; der sichtbare Strich liegt knapp innerhalb des Rands.
            scene.Canvas.Add(new SpriteDraw(_ring, pos, new Vec2(radius * 2f, radius * 2f * RingFlatten) + Vec2.One * RingPx,
                SpriteLayer.GroundMark) { Color = color });
        }
    }

    /// <summary>Nennt die Farben der Brüder; an ihnen hängt, wer wo ist (W-40).</summary>
    internal static class BrotherColors
    {
        // Kai cyan, Milo magenta.
        private static readonly Rgba Big = new Rgba(70, 225, 255);
        private static readonly Rgba Small = new Rgba(255, 90, 210);

        public static Rgba Of(BrotherId brother)
        {
            return brother == BrotherId.Big ? Big : Small;
        }
    }
}
