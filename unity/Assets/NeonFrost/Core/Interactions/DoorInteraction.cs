using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Items;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Interactions
{
    // Hack, Schlüsselkarte, Dietrich; leise auf und zu.
    /// <summary>
    /// Öffnet Schlösser und, geduckt, Türen. Ein Hacker braucht nichts; eine Schlüsselkarte öffnet sofort und ist dann
    /// verbraucht; sonst bleibt der langsame, klickende Dietrich. Wer schleicht, spart seine Karte und nimmt den Dietrich.
    /// </summary>
    internal sealed class DoorInteraction : Interaction
    {
        private const string UnlockedSound = "hack_done";
        private const string ClickSound = "door_locked";
        // Pegel des leisen Klickens beim Schleichen.
        private const float ClickLevel = 0.67f;

        /// <summary>Nennt, womit dieser Bruder die Tür gerade öffnet oder schließt.</summary>
        private enum Means
        {
            Hack,
            Keycard,
            Lockpick,
            SneakOpen,
            SneakClose
        }

        public override bool TryFind(FloorContext c, Player player, out InteractionTarget target)
        {
            Door door = FindDoor(c, player);
            target = default;
            if (door == null)
            {
                return false;
            }

            Means means = MeansOf(c, player, door);
            target = new InteractionTarget(this, door.Id, DoorActions.CenterOf(c, door), SecondsOf(c, player, means),
                textKey: TextOf(means));
            return true;
        }

        public override void Hold(FloorContext c, Player player, in InteractionTarget target)
        {
            Door door = DoorOf(c, target.Id);
            if (MeansOf(c, player, door) != Means.Lockpick)
            {
                return;
            }

            door.State.ClickLeft -= c.Dt;
            if (door.State.ClickLeft <= 0f)
            {
                door.State.ClickLeft = c.Tuning.Doors.LockpickClickSeconds;
                NoiseService.Make(c, target.Pos, c.Tuning.Doors.LockpickNoiseRadiusPx, player.Id, isLoud: false);
                c.Emit(new SimEvent(SimEventKind.Sound, player.Id, pos: target.Pos, amount: ClickLevel, key: ClickSound));
            }
        }

        public override void Complete(FloorContext c, Player player, in InteractionTarget target)
        {
            DoorTuning tuning = c.Tuning.Doors;
            Door door = DoorOf(c, target.Id);
            Means means = MeansOf(c, player, door);
            door.State.HeldBy = player.Id;
            if (means == Means.SneakOpen)
            {
                DoorActions.Open(c, door, player.Id, tuning.OpenSeconds, tuning.SneakNoiseRadiusPx, isLoud: false);
                return;
            }

            if (means == Means.SneakClose)
            {
                DoorActions.TryClose(c, door, player.Id, 0f);
                return;
            }

            if (means == Means.Keycard)
            {
                Pockets.TryTake(player, PickupKeys.Keycard);
            }

            DoorActions.Unlock(c, door, player.Id);
            c.Emit(new SimEvent(SimEventKind.Sound, player.Id, pos: target.Pos, amount: 1f, key: UnlockedSound));
        }

        /// <summary>Nächste Tür geradeaus; über Eck zählt keine, dort käme man auch nicht hindurch.</summary>
        private static Door FindDoor(FloorContext c, Player player)
        {
            float range = c.Tuning.Interaction.DoorRangePx;
            Door nearest = null;
            float best = float.MaxValue;
            foreach (Door door in c.Floor.DoorList)
            {
                Vec2 offset = DoorActions.CenterOf(c, door) - player.Pos;
                bool isAhead = MathF.Min(MathF.Abs(offset.X), MathF.Abs(offset.Y)) <= c.Map.TileSize * 0.5f;
                if (isAhead && MathF.Abs(offset.X) < range && MathF.Abs(offset.Y) < range && offset.LengthSquared < best
                    && IsUseful(c, player, door))
                {
                    nearest = door;
                    best = offset.LengthSquared;
                }
            }

            return nearest;
        }

        private static bool IsUseful(FloorContext c, Player player, Door door)
        {
            // Wer die Taste nach dem Öffnen weiterhält, meint nicht gleich das Schließen.
            if (door.State.IsDestroyed || door.State.HeldBy == player.Id)
            {
                return false;
            }

            if (door.State.IsOpen)
            {
                return DoorActions.IsQuiet(player) && !DoorActions.IsOccupied(c.Floor, door);
            }

            return door.State.IsLocked || DoorActions.IsQuiet(player);
        }

        private static Means MeansOf(FloorContext c, Player player, Door door)
        {
            if (door.State.IsOpen)
            {
                return Means.SneakClose;
            }

            if (!door.State.IsLocked)
            {
                return Means.SneakOpen;
            }

            if (HackSeconds(c, player) < c.Tuning.Doors.LockpickSeconds)
            {
                return Means.Hack;
            }

            return !DoorActions.IsQuiet(player) && player.Inventory.CountOf(PickupKeys.Keycard) > 0 ? Means.Keycard : Means.Lockpick;
        }

        private static float SecondsOf(FloorContext c, Player player, Means means)
        {
            switch (means)
            {
                case Means.Hack:
                    return HackSeconds(c, player);
                case Means.Keycard:
                    return 0f;
                case Means.Lockpick:
                    return c.Tuning.Doors.LockpickSeconds;
                case Means.SneakOpen:
                    return c.Tuning.Doors.SneakOpenSeconds;
                default:
                    return c.Tuning.Doors.SneakCloseSeconds;
            }
        }

        private static string TextOf(Means means)
        {
            switch (means)
            {
                case Means.Hack:
                    return "stations.door_hack";
                case Means.Keycard:
                    return "stations.door_key";
                case Means.Lockpick:
                    return "stations.door_pick";
                case Means.SneakOpen:
                    return "stations.door_open";
                default:
                    return "stations.door_close";
            }
        }

        /// <summary>Wer Türen hacken kann, hat eine Dauerwirkung auf diesen Wert; ohne sie bleibt es beim Dietrich.</summary>
        private static float HackSeconds(FloorContext c, Player player)
        {
            return PlayerStats.Of(c, player, Stat.DoorHackSeconds, c.Tuning.Doors.LockpickSeconds);
        }

        private static Door DoorOf(FloorContext c, int id)
        {
            foreach (Door door in c.Floor.DoorList)
            {
                if (door.Id == id)
                {
                    return door;
                }
            }

            throw new InvalidOperationException("Die Tür " + id + " gibt es auf dieser Ebene nicht.");
        }
    }
}
