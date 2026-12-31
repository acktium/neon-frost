using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Weapons
{
    /// <summary>
    /// Sagt, was Kugeln und Schläge an Kacheln ausrichten: Scheiben brechen immer, Türen geben nach, Wände und verriegelte
    /// Türen brauchen ein Werkzeug (Trefferwirkung breach) oder eine Explosion.
    /// </summary>
    internal static class WeaponTiles
    {
        private const string DoorBashSound = "door_bash";

        /// <summary>Schaden der Waffe an Wänden und verriegelten Türen je Treffer; 0, wenn sie kein Werkzeug ist.</summary>
        public static float BreachOf(FloorContext c, WeaponDef weapon)
        {
            float damage = 0f;
            if (weapon != null)
            {
                WeaponBlocks blocks = c.Blocks.Weapon(weapon.Id);
                for (int i = 0; i < blocks.OnHit.Count; i++)
                {
                    damage = MathF.Max(damage, blocks.OnHit[i].TileDamage);
                }
            }

            return damage;
        }

        /// <summary>Schaden eines Geschosses an der Kachel, an die es gerade stößt. Gegner zerlegen nur Scheiben.</summary>
        public static void HitByProjectile(FloorContext c, int x, int y, ProjectileState state)
        {
            string tile = c.Map.At(x, y).Id;
            if (state.IsLobbed || state.IsFlame)
            {
                return;
            }

            if (tile == TileKeys.Window)
            {
                TileService.Damage(c, x, y, HitRequest.Overkill, state.SourceId);
                return;
            }

            if (state.Side != SourceSide.Brother || state.DamageType == DamageType.Explosive)
            {
                return;
            }

            CombatTuning combat = c.Tuning.Combat;
            float breach = BreachOf(c, state.Weapon);
            float damage = breach;
            if (breach <= 0f && tile == TileKeys.Door)
            {
                damage = state.DamageType == DamageType.Kinetic ? combat.BulletTileDamage : combat.OtherTileDamage;
            }

            if (breach <= 0f && tile == TileKeys.LockedDoor)
            {
                TileService.ReportHeld(c, x, y, state.SourceId);
            }

            TileService.Damage(c, x, y, damage, state.SourceId, isTool: breach > 0f);
        }

        /// <summary>Schaden eines Schlags; gegen Türen ist er zu hören.</summary>
        /// <param name="damage">Schaden des Schlags mit Boni.</param>
        public static void HitByMelee(FloorContext c, int x, int y, WeaponDef weapon, float damage, int sourceId)
        {
            CombatTuning combat = c.Tuning.Combat;
            string tile = c.Map.At(x, y).Id;
            Vec2 pos = c.Map.CenterOf(x, y);
            if (tile == TileKeys.Door || tile == TileKeys.LockedDoor)
            {
                c.Emit(new SimEvent(SimEventKind.Sound, sourceId, pos: pos, amount: 1f, key: DoorBashSound));
            }

            float breach = BreachOf(c, weapon);
            float strong = MathF.Max(breach, damage * combat.MeleeTileDamageFactor);
            if (tile == TileKeys.Window)
            {
                TileService.Damage(c, x, y, HitRequest.Overkill, sourceId);
            }
            else if (tile == TileKeys.Door)
            {
                TileService.Damage(c, x, y, strong, sourceId);
                NoiseService.Make(c, pos, combat.DoorBashNoiseRadiusPx, sourceId);
            }
            else if (breach > 0f)
            {
                TileService.Damage(c, x, y, strong, sourceId, isTool: true);
            }
            else if (tile == TileKeys.LockedDoor)
            {
                float weak = MathF.Max(combat.MeleeLockedDoorMinDamage, damage * combat.MeleeLockedDoorDamageFactor);
                if (weak < c.Tuning.Doors.LockedMinHitDamage)
                {
                    TileService.ReportHeld(c, x, y, sourceId);
                }

                TileService.Damage(c, x, y, weak, sourceId);
                NoiseService.Make(c, pos, combat.LockedDoorBashNoiseRadiusPx, sourceId);
            }
        }
    }
}
