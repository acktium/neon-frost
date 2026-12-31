using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Der einzige Weg, den Modus eines Bruders zu wechseln. Was ein Modus erlaubt, steht in PlayerRules.</summary>
    internal static class PlayerModes
    {
        /// <param name="seconds">Dauer; 0 bei Modi ohne Uhr (Channeling, Downed).</param>
        public static void Enter(Player player, PlayerMode mode, float seconds)
        {
            player.Mode = mode;
            player.ModeLeft = seconds;
            player.ModeSeconds = 0f;
            if (mode != PlayerMode.Channeling)
            {
                player.Interaction.TargetId = 0;
                player.Interaction.HeldSeconds = 0f;
                player.Interaction.IsTapped = false;
                player.Motion.TakedownTargetId = 0;
            }
        }

        /// <summary>Zurück zu Free, außer der Bruder liegt am Boden.</summary>
        public static void Leave(Player player)
        {
            if (!player.IsDowned)
            {
                Enter(player, PlayerMode.Free, 0f);
            }
        }

        /// <summary>Bruder geht zu Boden: steht still, verliert Tarnung und alle Zustände. Aufhelfen macht ReviveSystem.</summary>
        public static void GoDown(FloorContext c, Player player, int sourceId)
        {
            for (StatusKind kind = StatusKind.Burning; kind <= StatusKind.Slowed; kind++)
            {
                StatusService.End(c, player, kind);
            }

            Enter(player, PlayerMode.Downed, 0f);
            player.Velocity = Vec2.Zero;

            // Am Boden ruht der Rückstoß; ohne das rutschte er nach dem Aufhelfen vom Treffer davor weiter.
            player.Knockback = Vec2.Zero;
            player.Ability.CloakLeft = 0f;
            player.Revive.DownSeconds = 0f;
            player.Revive.DownCount++;
            c.Run.Statistics.Downs++;
            AttackDirector.CancelAgainst(c, player.Id);
            c.Emit(new SimEvent(SimEventKind.Downed, sourceId, player.Id, player.Pos));
        }
    }
}
