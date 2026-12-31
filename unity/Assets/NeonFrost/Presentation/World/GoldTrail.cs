using System;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Streut nach dem ersten Sieg goldene Funken hinter laufende Brüder. Reiner Schmuck: wenige, kleine Funken, die das Spiel nie
    /// sieht. Wer liegt, getarnt oder versteckt ist, hinterlässt keine.
    /// </summary>
    internal sealed class GoldTrail
    {
        private const float SecondsPerSpark = 0.22f;
        private const float SparkSeconds = 0.55f;
        private const float SparkSizePx = 4f;
        private const float DriftPxPerSecond = 14f;
        private const float LowestWalkPxPerSecond = 40f;

        // Die Füße liegen etwas unter der Mitte der Figur.
        private static readonly Vec2 Feet = new Vec2(0f, 10f);
        private static readonly Rgba Gold = new Rgba(255, 205, 90);

        private float _left;

        /// <summary>Wahr, wenn die Brüder schon gesiegt haben und die Spur nicht abgeschaltet ist.</summary>
        public bool IsOn { get; set; }

        public void Update(FloorState floor, Particles particles, float deltaSeconds)
        {
            _left -= deltaSeconds;
            if (!IsOn || _left > 0f)
            {
                return;
            }

            _left = SecondsPerSpark;
            foreach (Player player in floor.Players)
            {
                if (player.IsStanding && !player.Ability.IsCloaked && !player.IsHidden
                    && player.Velocity.Length > LowestWalkPxPerSecond)
                {
                    particles.Spray(player.Pos + Feet, -MathUtil.Pi / 2f, MathUtil.Pi / 2f, 1, DriftPxPerSecond, SparkSeconds,
                        SparkSizePx, Gold);
                }
            }
        }
    }
}
