using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Durch einen Boss läuft und rollt niemand hindurch: Sein Körper schiebt die Brüder hinaus und beendet ihre Rolle.</summary>
    internal static class BossBody
    {
        // So tief dürfen sich die Körper überlappen, damit Berührung noch zählt.
        private const float OverlapPx = 4f;

        public static void Block(FloorContext c, Npc boss)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                Vec2 offset = player.Pos - boss.Pos;
                float missing = boss.Radius + player.Radius - OverlapPx - offset.Length;
                if (!player.IsStanding || missing <= 0f)
                {
                    continue;
                }

                MotionService.Move(c, player, (offset.LengthSquared > 1f ? offset.Normalized : boss.Facing) * missing);
                if (player.Mode == PlayerMode.Rolling || player.Mode == PlayerMode.Leaping)
                {
                    // Nur wer hineinrollt, bekommt eine Antwort; der Sprungschlag ist ein Angriff und kein Ausweichen.
                    boss.BossFight.IsAnswerDue |= player.Mode == PlayerMode.Rolling && boss.BossFight.IsAwake;
                    PlayerModes.Leave(player);
                }
            }
        }
    }
}
