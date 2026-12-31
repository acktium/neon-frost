using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>Setzt ein Geschoss in die Welt; gemeinsam für Kugeln, Flammen und geworfene Granaten.</summary>
    internal static class Launcher
    {
        /// <summary>Falsch, wenn schon so viele Geschosse fliegen, wie das Spiel verträgt.</summary>
        public static bool HasRoom(FloorContext c)
        {
            return c.Floor.ProjectileList.Count + c.Floor.NewProjectiles.Count < c.Tuning.Combat.MaxProjectiles;
        }

        /// <summary>Erzeugt ein Geschoss mit allem, was vom Angriff kommt; Abpraller, Durchschlag und Zünder setzt der Baustein.</summary>
        public static Projectile Launch(FloorContext c, in AttackUse use, Vec2 muzzle, Vec2 velocity, float radius, float range,
            string sprite)
        {
            var projectile = new Projectile(c.Floor.NextId())
            {
                Pos = muzzle,
                PrevPos = muzzle,
                Velocity = velocity,
                Radius = radius,
                Sprite = sprite,
                Color = use.Weapon.Color
            };
            ProjectileState state = projectile.State;
            state.SourceId = use.SourceId;
            state.Side = use.Side;
            state.Weapon = use.Weapon;
            state.Damage = use.Damage;
            state.DamageType = use.Weapon.DamageType;
            state.BonusFactor = use.BonusFactor;
            state.IsCrit = (use.Flags & HitFlags.Crit) != 0;
            state.AmbushFactor = use.AmbushFactor;
            state.KnockbackPxPerSecond = use.Knockback;
            state.RangeLeft = range;
            state.RangeTotal = range;
            c.Floor.NewProjectiles.Add(projectile);
            return projectile;
        }

        /// <summary>Meldet den Schuss für Ton, Mündungsfeuer und Hülse.</summary>
        public static void ReportShot(FloorContext c, in AttackUse use, Vec2 muzzle, Vec2 direction)
        {
            c.Emit(new SimEvent(SimEventKind.Shot, use.SourceId, pos: muzzle, dir: direction, key: use.Weapon.Id, flags: use.Flags));
        }
    }
}
