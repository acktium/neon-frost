using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Hält Spuren am Boden: Besiegte, Flecken, Ruß, Hülsen, Fußstapfen. Der Vorrat ist fest; die ältesten Spuren
    /// verblassen, bevor neue sie ersetzen, und manche verblassen von selbst.
    /// </summary>
    internal sealed class Decals
    {
        // So viele der ältesten Spuren verblassen schon, wenn der Vorrat voll ist.
        private const int FadingAtTheEnd = 6;

        private readonly Decal[] _ring;
        private int _next;
        private int _count;

        public Decals(int capacity)
        {
            _ring = new Decal[capacity];
        }

        public int Count => _count;

        public void Clear()
        {
            _next = 0;
            _count = 0;
        }

        /// <param name="lifeSeconds">0 heißt: bleibt liegen, bis der Platz gebraucht wird.</param>
        /// <param name="slideTo">Dorthin rutscht die Spur im ersten Augenblick (Besiegte).</param>
        public void Add(SpriteRef sprite, Vec2 pos, Vec2 slideTo, Vec2 size, float rotation, Rgba color, float lifeSeconds = 0f,
            SpriteFlip flip = SpriteFlip.None)
        {
            _ring[_next] = new Decal
            {
                Sprite = sprite, From = pos, To = slideTo, Size = size, Rotation = rotation, Color = color, Life = lifeSeconds,
                Flip = flip
            };
            _next = (_next + 1) % _ring.Length;
            _count = Math.Min(_count + 1, _ring.Length);
        }

        public void Update(float deltaSeconds)
        {
            for (int i = 0; i < _count; i++)
            {
                _ring[i].Age += deltaSeconds;
            }
        }

        public void Paint(PaintScene scene)
        {
            const float SlideSeconds = 0.18f;
            int oldest = _count < _ring.Length ? 0 : _next;
            for (int i = 0; i < _count; i++)
            {
                ref Decal decal = ref _ring[(oldest + i) % _ring.Length];
                float slide = MathUtil.SmoothStep(0f, SlideSeconds, decal.Age);
                Vec2 pos = Vec2.Lerp(decal.From, decal.To, slide);
                float strength = _count == _ring.Length ? MathF.Min(1f, (i + 1f) / FadingAtTheEnd) : 1f;
                strength *= decal.Life > 0f ? MathUtil.Clamp01((decal.Life - decal.Age) / (decal.Life * 0.5f)) : 1f;
                if (strength > 0.01f && scene.Reach.Contains(pos))
                {
                    scene.Canvas.Add(new SpriteDraw(decal.Sprite, pos, decal.Size, SpriteLayer.Decal)
                    {
                        Rotation = decal.Rotation, Color = decal.Color.Faded(strength), Flip = decal.Flip
                    });
                }
            }
        }

        /// <summary>Beschreibt eine Spur.</summary>
        private struct Decal
        {
            public SpriteRef Sprite;
            public Vec2 From;
            public Vec2 To;
            public Vec2 Size;
            public float Rotation;
            public Rgba Color;
            public float Age;
            public float Life;
            public SpriteFlip Flip;
        }
    }
}
