using System;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>Beschreibt ein Teilchen: Funke, Tropfen, Rauch.</summary>
    internal struct Particle
    {
        public Vec2 Pos;
        public Vec2 Velocity;
        public float Age;
        public float Life;
        public float Size;

        /// <summary>Größe am Ende als Vielfaches der Anfangsgröße.</summary>
        public float EndScale;

        /// <summary>Anteil des Tempos, der je Sekunde verloren geht (Exponent).</summary>
        public float Drag;

        /// <summary>Wahr: gestreckt in Flugrichtung.</summary>
        public bool IsStreak;

        public Rgba Color;
        public SpriteRef Sprite;
    }

    /// <summary>
    /// Bewegt und malt Teilchen in einem festen Vorrat. Ist er halb voll, kommt nur noch jedes zweite dazu, ist er voll,
    /// keines mehr: Das Bild bleibt ruhig (W-10) und die Rechenzeit begrenzt. Der Zufall ist ein eigener Strom.
    /// </summary>
    internal sealed class Particles
    {
        public const int Capacity = 320;
        private const int CrowdedFrom = 170;
        private const ulong RandomSeed = 7340033UL;
        private const float StreakLengthPerSpeed = 0.022f;

        private readonly Particle[] _all = new Particle[Capacity];
        private readonly Rng _random = new Rng(RandomSeed, 2UL);
        private readonly SpriteRef _dot;
        private bool _skipsNext;

        public Particles(SpriteCatalog sprites)
        {
            _dot = sprites.Find("fx/spark_3");
        }

        public int Count { get; private set; }

        /// <summary>Zufall nur für das Bild; das Spiel benutzt ihn nie.</summary>
        public Rng Random => _random;

        public void Clear()
        {
            Count = 0;
        }

        public void Add(in Particle particle)
        {
            if (Count >= CrowdedFrom)
            {
                _skipsNext = !_skipsNext;
            }

            if (Count >= Capacity || (Count >= CrowdedFrom && _skipsNext))
            {
                return;
            }

            _all[Count] = particle;
            Count++;
        }

        /// <summary>Sprüht count Teilchen um eine Richtung; spread ist der halbe Fächer im Bogenmaß.</summary>
        public void Spray(Vec2 pos, float angle, float spread, int count, float speed, float life, float size, Rgba color,
            bool isStreak = false)
        {
            for (int i = 0; i < count; i++)
            {
                float direction = angle + _random.Range(-spread, spread);
                Add(new Particle
                {
                    Pos = pos, Velocity = Vec2.FromAngle(direction, speed * _random.Range(0.35f, 1f)),
                    Life = life * _random.Range(0.6f, 1.1f), Size = size, EndScale = 0.5f, Drag = 4.5f, Color = color,
                    Sprite = _dot, IsStreak = isStreak
                });
            }
        }

        /// <summary>Setzt eine Wolke: treibt langsam, wächst und verblasst.</summary>
        public void Puff(SpriteRef sprite, Vec2 pos, Vec2 velocity, float size, float life, Rgba color, float endScale = 1.8f)
        {
            Add(new Particle
            {
                Pos = pos, Velocity = velocity, Life = life, Size = size, EndScale = endScale, Drag = 1.5f, Color = color,
                Sprite = sprite
            });
        }

        public void Update(float deltaSeconds)
        {
            int kept = 0;
            for (int i = 0; i < Count; i++)
            {
                Particle particle = _all[i];
                particle.Age += deltaSeconds;
                if (particle.Age >= particle.Life)
                {
                    continue;
                }

                particle.Pos += particle.Velocity * deltaSeconds;
                particle.Velocity *= MathF.Exp(-particle.Drag * deltaSeconds);
                _all[kept] = particle;
                kept++;
            }

            Count = kept;
        }

        public void Paint(PaintScene scene)
        {
            for (int i = 0; i < Count; i++)
            {
                ref Particle particle = ref _all[i];
                if (!scene.Reach.Contains(particle.Pos))
                {
                    continue;
                }

                float done = particle.Age / particle.Life;
                float size = particle.Size * MathUtil.Lerp(1f, particle.EndScale, done);
                float length = particle.IsStreak
                    ? MathF.Max(size, particle.Velocity.Length * StreakLengthPerSpeed)
                    : size;
                scene.Canvas.Add(new SpriteDraw(particle.Sprite, particle.Pos, new Vec2(length, size), SpriteLayer.Effect)
                {
                    Rotation = particle.IsStreak ? particle.Velocity.Angle : 0f,
                    Color = particle.Color.Faded(1f - done * done)
                });
            }
        }
    }
}
