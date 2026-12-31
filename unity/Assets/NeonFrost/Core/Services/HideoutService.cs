using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Der einzige Weg in ein Versteck und wieder heraus. Wer drin ist, steht am Ort des Dings, ist unsichtbar und kann nur
    /// aussteigen. Zerbricht es oder geht es ihm schlecht (Feuer, Betäubung, am Boden), ist er sofort draußen.
    /// </summary>
    internal static class HideoutService
    {
        // Abstand und Körperplatz vor der Kante, wo jemand davorstehen oder aussteigen kann.
        private const float GapPx = 18f;
        private const float AccessRoomPx = 12f;

        private const string DoorSound = "door_open";
        // Pegel des Geräuschs: Einsteigen ist leise, Herausziehen laut. Reiner Klang ohne Wirkung auf das Gehör der Gegner.
        private const float EnterVolume = 0.35f;
        private const float PulledVolume = 1f;

        public static bool IsHideout(Prop prop)
        {
            return prop.Def.Interaction != null && prop.Def.Interaction.Kind == PropInteractionKind.Hideout;
        }

        /// <summary>Wer darin steckt; null, wenn es leer ist.</summary>
        public static Player OccupantOf(FloorState floor, Prop prop)
        {
            foreach (Player player in floor.PlayerList)
            {
                if (player.Hideout.PropId == prop.Id)
                {
                    return player;
                }
            }

            return null;
        }

        public static void Enter(FloorContext c, Player player, Prop prop)
        {
            HideoutState hideout = player.Hideout;
            hideout.Clear();
            hideout.EntryPos = player.Pos;
            hideout.AccessPos = AccessTo(c, prop, player.Pos);
            HideoutWitnesses.Note(c, player, prop);
            MakeNoise(c, player, c.Tuning.Hideout.EnterNoiseRadiusPx, EnterVolume);

            hideout.PropId = prop.Id;
            WeaponUse.BreakCloak(c, player);
            MotionService.Teleport(player, prop.Pos);
            player.Velocity = Vec2.Zero;
            player.Knockback = Vec2.Zero;
            PlayerModes.Enter(player, PlayerMode.Hidden, 0f);
            AttackDirector.CancelAgainst(c, player.Id);
            c.Notice(hideout.KnownLeft > 0f ? "notices.hideout_seen" : "notices.hideout_safe", player.Id);
        }

        /// <summary>Er steigt selbst aus.</summary>
        public static void Leave(FloorContext c, Player player)
        {
            StepOut(c, player);
            MakeNoise(c, player, c.Tuning.Hideout.LeaveNoiseRadiusPx, EnterVolume);
            player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, c.Tuning.Hideout.SafeSeconds);
        }

        /// <summary>Jemand reißt das Versteck auf: Der Bruder steht kurz benommen vor ihm.</summary>
        public static void PullOut(FloorContext c, Player player, Npc opener)
        {
            HideoutTuning tuning = c.Tuning.Hideout;
            StepOut(c, player);
            MakeNoise(c, player, tuning.PulledNoiseRadiusPx, PulledVolume);

            // Erst die Betäubung, dann der Schutz: Andersherum hielte er sie ab.
            StatusService.Start(c, player, StatusKind.Stunned, tuning.PulledStunSeconds, opener.Id, SourceSide.Npc);
            player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, tuning.SafeSeconds);
            opener.Brain.IsAlerted |= opener.Faction == Faction.Corp;
            CombatMoves.EnterCombat(c, opener, player);
            c.Notice("notices.hideout_opened", player.Id, importance: 2);
        }

        public static void Step(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (player.Hideout.PropId == 0)
                {
                    continue;
                }

                Prop prop = c.Floor.FindProp(player.Hideout.PropId);
                if (prop.IsDestroyed || !player.IsHidden || player.Status.Has(StatusKind.Burning))
                {
                    StepOut(c, player);
                    player.InvulnerableLeft = MathF.Max(player.InvulnerableLeft, player.IsDowned ? 0f : c.Tuning.Hideout.SafeSeconds);
                    continue;
                }

                HideoutHunt.Step(c, player, prop);
            }
        }

        /// <summary>Freier Platz dicht vor dem Ding, möglichst auf der Seite von near; ohne freien Platz near selbst.</summary>
        public static Vec2 AccessTo(FloorContext c, Prop prop, Vec2 near)
        {
            RectF body = prop.Body;
            Vec2 best = near;
            float bestDistance = float.MaxValue;
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    Vec2 spot = body.Center + new Vec2(x * (body.Width * 0.5f + GapPx), y * (body.Height * 0.5f + GapPx));
                    float distance = Vec2.Distance(spot, near);
                    if ((x != 0 || y != 0) && distance < bestDistance && Collision.IsFree(c.Floor, spot, AccessRoomPx)
                        && LineOfSight.IsClear(c.Floor, spot, body.Center))
                    {
                        best = spot;
                        bestDistance = distance;
                    }
                }
            }

            return best;
        }

        private static void StepOut(FloorContext c, Player player)
        {
            HideoutState hideout = player.Hideout;
            float radius = MotionService.CollisionRadius(c.Tuning, player);
            Vec2 spot = Collision.IsFree(c.Floor, hideout.EntryPos, radius) ? hideout.EntryPos
                : FreeSpot.Near(c.Floor, hideout.AccessPos, radius);
            hideout.Clear();
            MotionService.Teleport(player, spot);
            if (player.IsHidden)
            {
                PlayerModes.Leave(player);
            }
        }

        private static void MakeNoise(FloorContext c, Player player, float radius, float volume)
        {
            float factor = player.Input.IsHeld(Buttons.Sneak) ? c.Tuning.Hideout.SneakNoiseFactor : 1f;
            NoiseService.Make(c, player.Pos, radius * factor, player.Id, isLoud: false);
            c.Emit(new SimEvent(SimEventKind.Sound, player.Id, pos: player.Pos, amount: volume, key: DoorSound));
        }
    }
}
