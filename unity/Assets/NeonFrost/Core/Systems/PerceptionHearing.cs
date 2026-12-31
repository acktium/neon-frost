using NeonFrost.Core.Brains;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt Figuren hören: Leise Geräusche drehen nur den Kopf, laute schicken Feinde der Brüder zur Quelle. Wände und Böen
    /// dämpfen.
    /// </summary>
    internal static class PerceptionHearing
    {
        public static void Hear(FloorContext c, Npc npc)
        {
            if (npc.Brain.Mood == NpcMood.Combat || npc.Brain.Mood == NpcMood.Flee || npc.IsAlly)
            {
                return;
            }

            foreach (Noise noise in c.Floor.NoiseList)
            {
                if (noise.SourceId == npc.Id || !Reaches(c, noise, npc.Pos))
                {
                    continue;
                }

                Vec2 offset = noise.Pos - npc.Pos;
                npc.Facing = offset.LengthSquared > 0f ? offset.Normalized : npc.Facing;
                if (noise.IsLoud && FactionRules.IsHostileToBrothers(c, npc))
                {
                    SearchMoves.Begin(c, npc, noise.Pos, c.Tuning.Stealth.NoiseSearchSeconds);
                }
            }
        }

        private static bool Reaches(FloorContext c, Noise noise, Vec2 ear)
        {
            float radius = noise.RadiusPx * WeatherSystem.NoiseFactor(c.Tuning.Weather, c.Floor, noise.Pos);
            float distance = Vec2.Distance(noise.Pos, ear);
            return distance <= radius * c.Tuning.Stealth.WallNoiseFactor
                || distance <= radius && LineOfSight.IsClear(c.Floor, noise.Pos, ear);
        }
    }
}
