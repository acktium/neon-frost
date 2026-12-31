using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Systems
{
    /// <summary>Wirft eine leere Flasche in Blickrichtung. Sie verletzt niemanden; erst ihr Aufprall ist zu hören.</summary>
    internal static class PlayerDistraction
    {
        // Größe des Flugkörpers; die Flasche verletzt niemanden.
        private const float BottleRadiusPx = 4f;

        public static void TryThrow(FloorContext c, Player player)
        {
            if (!player.Input.IsPressed(Buttons.Distract) || !PlayerRules.Can(player, PlayerAction.Item))
            {
                return;
            }

            if (player.Motion.DistractCooldown > 0f || !Launcher.HasRoom(c))
            {
                c.Emit(new SimEvent(SimEventKind.Refused, player.Id, pos: player.Pos));
                return;
            }

            PlayerTuning tuning = c.Tuning.Player;
            player.Motion.DistractCooldown = tuning.DistractCooldownSeconds;
            Vec2 muzzle = Muzzle.Find(c, player.Pos, player.Facing);
            var bottle = new Projectile(c.Floor.NextId())
            {
                Pos = muzzle,
                PrevPos = muzzle,
                Velocity = player.Facing * tuning.DistractSpeedPxPerSecond,
                Radius = BottleRadiusPx,
                Sprite = tuning.DistractSprite,
                Color = c.Tuning.Feedback.BottleColor
            };
            bottle.State.SourceId = player.Id;
            bottle.State.Side = SourceSide.Brother;
            bottle.State.RangeLeft = tuning.DistractRangePx;
            bottle.State.RangeTotal = tuning.DistractRangePx;
            bottle.State.ImpactNoiseRadiusPx = tuning.DistractNoiseRadiusPx;
            c.Floor.NewProjectiles.Add(bottle);
        }
    }
}
