using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Zeigt, wer einen Boss abschirmt: eine Linie von ihm zu jedem Helfer, dazu Ringe um beide. Solange eine Linie steht,
    /// nimmt der Boss nur einen Teil des Schadens.
    /// </summary>
    internal sealed class GuardLinks
    {
        private const float LinkPx = 2f;
        private const float RingPx = 2f;
        private const float BossChestPx = 20f;
        private const float HelperChestPx = 12f;
        private const float BossRingGapPx = 10f;
        private const float HelperRingGapPx = 8f;

        private static readonly Rgba LinkColor = new Rgba(60, 110, 210);
        private static readonly Rgba HelperColor = new Rgba(110, 170, 255);
        private static readonly Rgba BossColor = new Rgba(70, 120, 220);

        private readonly ShapePen _pen;

        public GuardLinks(SpriteCatalog sprites)
        {
            _pen = new ShapePen(sprites) { Layer = SpriteLayer.GroundMark, Glows = true };
        }

        /// <summary>Wahr, solange ein stehender Helfer Schaden von diesem Boss abhält.</summary>
        public static bool IsGuarded(FloorState floor, int bossId)
        {
            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                if (Guards(floor.Npcs[i], bossId))
                {
                    return true;
                }
            }

            return false;
        }

        public void Paint(PaintScene scene)
        {
            FloorState floor = scene.Floor;
            for (int i = 0; i < floor.Npcs.Count; i++)
            {
                Npc boss = floor.Npcs[i];
                if (boss.IsBoss && boss.IsStanding)
                {
                    PaintBoss(scene, boss);
                }
            }
        }

        private static bool Guards(Npc helper, int bossId)
        {
            return helper.Brain.BossId == bossId && helper.IsStanding && helper.Brain.BossGuardFactor < 1f;
        }

        private void PaintBoss(PaintScene scene, Npc boss)
        {
            Vec2 center = scene.Between(boss.PrevPos, boss.Pos);
            bool isGuarded = false;
            for (int i = 0; i < scene.Floor.Npcs.Count; i++)
            {
                Npc helper = scene.Floor.Npcs[i];
                if (!Guards(helper, boss.Id))
                {
                    continue;
                }

                isGuarded = true;
                Vec2 pos = scene.Between(helper.PrevPos, helper.Pos);
                if (scene.Reach.Contains(center) || scene.Reach.Contains(pos))
                {
                    _pen.Line(scene.Canvas, center - new Vec2(0f, BossChestPx), pos - new Vec2(0f, HelperChestPx), LinkPx, LinkColor);
                }

                if (scene.Reach.Contains(pos))
                {
                    _pen.Circle(scene.Canvas, pos, helper.Radius + HelperRingGapPx, RingPx, HelperColor);
                }
            }

            if (isGuarded && scene.Reach.Contains(center))
            {
                _pen.Circle(scene.Canvas, center, boss.Radius + BossRingGapPx, RingPx, BossColor);
            }
        }
    }
}
