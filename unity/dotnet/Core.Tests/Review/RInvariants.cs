using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>Sucht in einem Augenblick des Spiels nach allem, was nie sein darf, und nennt es in Worten.</summary>
    internal sealed class RInvariants
    {
        // Mehr als Rundung: So tief darf niemand auch nur einen Schritt lang in einer Wand stehen.
        private const float MaxDepthPx = 0.5f;
        private const float Rounding = 0.01f;

        // Großzügige Deckel gegen unbegrenztes Wachsen; kein Balancewert.
        private const int MaxProjectiles = 250;
        private const int MaxZones = 250;
        private const int MaxPickups = 500;
        private const int MaxNpcs = 160;
        private const int MaxEvents = 600;
        private const int MaxNoises = 200;

        private readonly List<string> found = new List<string>();

        public IReadOnlyList<string> Find(FloorContext c)
        {
            found.Clear();
            FloorState floor = c.Floor;
            foreach (Player player in floor.Players)
            {
                CheckActor(c, player, "Bruder " + player.Brother);
                CheckPlayer(floor, player);
            }

            foreach (Npc npc in floor.Npcs)
            {
                CheckActor(c, npc, npc.Kind + " #" + npc.Id);
                CheckNpc(floor, npc);
            }

            CheckRights(floor);
            CheckThings(c);
            return found;
        }

        private void CheckActor(FloorContext c, Actor actor, string name)
        {
            Need(IsFinite(actor.Pos) && IsFinite(actor.PrevPos) && IsFinite(actor.Velocity) && IsFinite(actor.Knockback), name + ": Ort");
            Need(IsFinite(actor.Facing) && System.MathF.Abs(actor.Facing.Length - 1f) < Rounding, name + ": Blick " + actor.Facing);
            Need(float.IsFinite(actor.Health) && actor.Health >= 0f && actor.Health <= actor.MaxHealth + Rounding,
                name + ": Leben " + actor.Health + " von " + actor.MaxHealth);
            Need(float.IsFinite(actor.Shield) && actor.Shield >= 0f, name + ": Schild " + actor.Shield);
            Need(c.Map.Contains(c.Map.ToTile(actor.Pos.X), c.Map.ToTile(actor.Pos.Y)), name + ": außerhalb der Karte " + actor.Pos);
            float depth = Collision.Depth(c.Floor, actor.Pos, MotionService.CollisionRadius(c.Tuning, actor), actor.IsFlying);
            // Wer sich versteckt, steckt mit Absicht in einem Ding.
            Need(depth <= MaxDepthPx || actor is Player { IsHidden: true },
                name + ": steckt " + depth + " px tief in der Wand bei " + actor.Pos);
        }

        private void CheckPlayer(FloorState floor, Player player)
        {
            string name = "Bruder " + player.Brother;
            Need(player.IsDowned == player.Health <= 0f, name + ": Modus " + player.Mode + " bei Leben " + player.Health);
            bool isHeld = player.Mode == PlayerMode.Stunned || player.Mode == PlayerMode.Frozen || player.Mode == PlayerMode.Asleep;
            Need(isHeld == player.Status.IsDisabled, name + ": Modus " + player.Mode + ", festgehalten " + player.Status.IsDisabled);
            Need(player.IsHidden == (player.Hideout.PropId != 0), name + ": Modus " + player.Mode + ", Versteck " + player.Hideout.PropId);
            Need(player.Weapons.Guns.Count == 0 || player.Weapons.ActiveGun < player.Weapons.Guns.Count, name + ": Waffenplatz");
            foreach (WeaponSlot gun in player.Weapons.Guns)
            {
                Need(gun.Magazine >= 0 && gun.Magazine <= gun.Def.MagazineSize && gun.Reserve >= 0
                    && (gun.Def.HasEndlessAmmo || gun.Magazine + gun.Reserve <= gun.Def.MaxAmmo * 2),
                    name + ": " + gun.Def.Id + " " + gun.Magazine + "/" + gun.Reserve);
            }

            foreach (ItemStack stack in player.Inventory.Items)
            {
                Need(stack.Count > 0, name + ": leerer Stapel " + stack.Item);
            }

            Need(!player.IsDowned || floor.Director.Rights.All(right => right.TargetId != player.Id),
                name + ": liegt und wird angegriffen");
        }

        private void CheckNpc(FloorState floor, Npc npc)
        {
            string name = npc.Kind + " #" + npc.Id;
            bool hasRight = AttackDirector.HasRight(floor, npc.Id);
            Need(npc.Brain.Plan == null || hasRight, name + ": Ansage ohne Recht");
            Need(!hasRight || npc.IsStanding, name + ": Recht über den Tod hinaus");
            Need(!hasRight || !npc.Status.IsDisabled, name + ": Recht trotz Betäubung");
            Need(npc.Health > 0f || npc.Removed || floor.HitStop.Left > 0f, name + ": tot und nicht abgeräumt");
        }

        private void CheckRights(FloorState floor)
        {
            foreach (AttackRight right in floor.Director.Rights)
            {
                Npc npc = floor.FindNpc(right.SourceId);
                Prop prop = floor.FindProp(right.SourceId);
                Need(npc != null || prop != null && !prop.IsDestroyed, "Recht ohne Besitzer: " + right.SourceId);
                Need(right.SecondsLeft > 0f || AttackDirector.PlanOf(floor, right.SourceId) != null,
                    "Abgelaufenes Recht: " + right.SourceId);
                Need(float.IsFinite(right.SecondsLeft), "Recht ohne Ende: " + right.SourceId);
            }
        }

        private void CheckThings(FloorContext c)
        {
            FloorState floor = c.Floor;
            foreach (Projectile projectile in floor.Projectiles)
            {
                Need(IsFinite(projectile.Pos) && IsFinite(projectile.Velocity), "Geschoss " + projectile.Sprite + ": " + projectile.Pos);
                Need(c.Map.Contains(c.Map.ToTile(projectile.Pos.X), c.Map.ToTile(projectile.Pos.Y)), "Geschoss draußen: " + projectile.Pos);
            }

            foreach (Pickup pickup in floor.Pickups)
            {
                Need(IsFinite(pickup.Pos) && c.Map.Contains(c.Map.ToTile(pickup.Pos.X), c.Map.ToTile(pickup.Pos.Y)), "Fund " + pickup.Item);
                // Loses fliegt durch Wände heran; auf einen Fund in der Schwelle darf eine Tür zufallen.
                string tile = c.Map.At(pickup.Pos).Id;
                bool isInWall = c.Map.IsSolid(c.Map.ToTile(pickup.Pos.X), c.Map.ToTile(pickup.Pos.Y)) && !tile.StartsWith("door");
                Need(!isInWall || PickupService.IsLoose(pickup), "Fund in der Wand: " + pickup.Item + " " + pickup.Pos + " " + tile);
            }

            foreach (Zone zone in floor.Zones)
            {
                Need(IsFinite(zone.Pos) && float.IsFinite(zone.Radius) && zone.Radius > 0f, "Zone " + zone.Pos);
            }

            Need(floor.Projectiles.Count <= MaxProjectiles, "Zu viele Geschosse: " + floor.Projectiles.Count);
            Need(floor.Zones.Count <= MaxZones, "Zu viele Zonen: " + floor.Zones.Count);
            Need(floor.Pickups.Count <= MaxPickups, "Zu viele Funde: " + floor.Pickups.Count);
            Need(floor.Npcs.Count <= MaxNpcs, "Zu viele Figuren: " + floor.Npcs.Count);
            Need(c.Events.Count <= MaxEvents, "Zu viele Ereignisse: " + c.Events.Count);
            Need(floor.Noises.Count <= MaxNoises, "Zu viele Geräusche: " + floor.Noises.Count);
            Need(IsAscending(floor.Npcs.Select(npc => npc.Id)) && IsAscending(floor.Projectiles.Select(shot => shot.Id))
                && IsAscending(floor.Zones.Select(zone => zone.Id)) && IsAscending(floor.Pickups.Select(pickup => pickup.Id)),
                "Reihenfolge");
            Need(c.Run.Chips >= 0 && c.Run.Chips <= c.Run.MaxChips, "Klon-Chips " + c.Run.Chips);
            Need(c.Run.Credits >= 0, "Credits " + c.Run.Credits);
            Need(c.Events.All(happened => IsFinite(happened.Pos) && IsFinite(happened.Dir) && float.IsFinite(happened.Amount)),
                "Ereignis mit ungültiger Zahl");
        }

        private static bool IsAscending(IEnumerable<int> ids)
        {
            int last = 0;
            foreach (int id in ids)
            {
                if (id <= last)
                {
                    return false;
                }

                last = id;
            }

            return true;
        }

        private static bool IsFinite(Vec2 value)
        {
            return float.IsFinite(value.X) && float.IsFinite(value.Y);
        }

        private void Need(bool isFine, string problem)
        {
            if (!isFine)
            {
                found.Add(problem);
            }
        }
    }
}
