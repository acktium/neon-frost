using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Zeigt auf dem Boden, wer gerade auftritt: ein flacher Ring, der sich auf die Figur zuzieht und dann stehen bleibt. Flach
    /// wie die Kennringe, damit ihn niemand für die Fläche eines angesagten Angriffs hält.
    /// </summary>
    internal sealed class EntranceRing
    {
        private const float Flatten = 0.43f;
        private const float StartFactor = 1.7f;
        private const float CloseShare = 0.3f;
        private const float FadeShare = 0.25f;
        private const float InnerFactor = 0.86f;

        private readonly EntranceTuning _tuning;
        private readonly SpriteRef _ring;

        public EntranceRing(EntranceTuning tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _ring = sprites.Find("fx/ring");
        }

        public static Rgba ColorOf(EntranceRole role)
        {
            return role == EntranceRole.Psycho ? new Rgba(255, 80, 90)
                : role == EntranceRole.Elite ? new Rgba(120, 175, 255) : new Rgba(255, 200, 80);
        }

        public void Paint(PaintScene scene)
        {
            EntranceState entrance = scene.Floor.Entrance;
            Npc npc = entrance.IsActive ? scene.Floor.FindNpc(entrance.ActorId) : null;
            if (npc == null || scene.Roofs.Hides(npc.Pos))
            {
                return;
            }

            Vec2 pos = scene.Between(npc.PrevPos, npc.Pos);
            if (!scene.Reach.Contains(pos))
            {
                return;
            }

            float left = entrance.Left / entrance.Total;
            float opening = MathUtil.Clamp01(1f - (1f - left) / CloseShare);
            float radius = (entrance.Role == EntranceRole.Boss ? _tuning.BossRingPx : _tuning.RingPx) * (1f + (StartFactor - 1f) * opening);
            Rgba color = ColorOf(entrance.Role).Faded(MathUtil.Clamp01(left / FadeShare));
            Ring(scene, pos, radius, color);
            Ring(scene, pos, radius * InnerFactor, color.Faded(0.5f));
        }

        private void Ring(PaintScene scene, Vec2 pos, float radius, Rgba color)
        {
            var size = new Vec2(radius * 2f, radius * 2f * Flatten);
            scene.Canvas.Add(new SpriteDraw(_ring, pos, size, SpriteLayer.GroundMark) { Color = color });
        }
    }
}
