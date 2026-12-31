using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Der einzige Weg, eine Figur zu erzeugen, beim Bau der Ebene wie mitten im Spiel. Leben, Schaden und Tempo wachsen hier
    /// mit Ebene und Implantaten der Brüder (tuning/enemies), sonst nirgends.
    /// </summary>
    internal static class Spawner
    {
        private const string ArmoredName = "names.armored";

        /// <summary>Erzeugt eine Figur mitten im Spiel; sie handelt ab dem nächsten Schritt.</summary>
        public static Npc Spawn(FloorContext c, string kind, NpcOrigin origin, IReadOnlyList<string> affixes = null)
        {
            Npc npc = Create(c, kind, origin, null, affixes);
            c.Floor.NewNpcs.Add(npc);
            c.Emit(new SimEvent(SimEventKind.Spawned, npc.Id, pos: npc.Pos, key: kind));
            return npc;
        }

        /// <param name="faction">Abweichende Seite aus dem Level; null heißt: wie in der Art.</param>
        public static Npc Create(FloorContext c, string kind, NpcOrigin origin, Faction? faction, IReadOnlyList<string> affixes)
        {
            var npc = new Npc(c.Floor.NextId(), kind) { Origin = origin, Facing = Vec2.FromAngle(origin.FacingRadians) };
            MotionService.Teleport(npc, origin.Home);
            if (c.Content.Bosses.Contains(kind))
            {
                FillFromBoss(c, npc, c.Content.Bosses[kind]);
            }
            else
            {
                FillFromEnemy(c, npc, c.Content.Enemies[kind]);
            }

            StandFree(c, npc);
            npc.Faction = faction ?? npc.Faction;
            Toughen(c, npc);
            InstallAffixes(c, npc, affixes);
            Prepare(c, npc);
            return npc;
        }

        // Karten setzen manche Figur ein paar Pixel zu nah an eine Wand oder ein Ding; sie rückt so weit wie nötig davon ab.
        private static void StandFree(FloorContext c, Npc npc)
        {
            // In einer Ecke stößt sie nacheinander an beide Seiten.
            const int Pushes = 3;
            float radius = MotionService.CollisionRadius(c.Tuning, npc);
            for (int i = 0; i < Pushes; i++)
            {
                Collision.Depth(c.Floor, npc.Pos, radius, npc.IsFlying, out Vec2 push);
                MotionService.Teleport(npc, npc.Pos + push);
            }
        }

        private static void FillFromBoss(FloorContext c, Npc npc, BossDef boss)
        {
            EnemyTuning tuning = c.Tuning.Enemies;
            int floors = c.Floor.Number - 1;
            float mods = AverageMods(c);
            npc.Boss = boss;
            npc.BossFight = new BossState();
            npc.Name = boss.Name;
            npc.Character = boss.Character;
            npc.Radius = boss.RadiusPx;
            npc.Body = boss.Body;
            npc.Faction = boss.Faction;
            npc.SightPx = boss.SightPx;
            npc.SpeedPxPerSecond = boss.SpeedPxPerSecond;
            npc.DamageFactor = tuning.BossDamageFactor * (1f + tuning.BossDamagePerMod * mods);
            float health = boss.Health * (1f + tuning.BossHealthPerFloor * floors) * (1f + tuning.BossHealthPerMod * mods);
            HealService.Initialize(npc, health * SoloFactor(c), health * SoloFactor(c));
        }

        private static void FillFromEnemy(FloorContext c, Npc npc, EnemyDef enemy)
        {
            EnemyTuning tuning = c.Tuning.Enemies;
            npc.Enemy = enemy;
            npc.Name = enemy.Name;
            npc.Character = c.Outfit.Pick(enemy.Characters);
            npc.Radius = enemy.RadiusPx;
            npc.Body = enemy.Body;
            npc.Faction = enemy.Faction;
            npc.SightPx = enemy.SightPx;
            npc.IsFlying = enemy.IsFlying;
            npc.SpeedPxPerSecond = enemy.SpeedPxPerSecond * (enemy.Attack == null ? 1f
                : enemy.Attack.Shot == null ? tuning.BrawlerSpeedFactor : tuning.ShooterSpeedFactor);
            float health = enemy.Health;
            if (enemy.Attack != null)
            {
                int floors = c.Floor.Number - 1;
                float mods = AverageMods(c);

                // Klone, Söldnerin und Rudi behalten ihr Leben; nur Kampfgegner werden mit der Ebene zäher.
                health *= enemy.CanBeElite
                    ? (tuning.HealthBase + tuning.HealthPerFloor * floors) * (1f + tuning.HealthPerMod * mods) * SoloFactor(c)
                    : 1f;
                npc.DamageFactor = (tuning.DamageBase + tuning.DamagePerFloor * floors) * (1f + tuning.DamagePerMod * mods);
            }

            if (npc.Origin.HasArmorPlates)
            {
                npc.Body = BodyKind.Armor;
                health *= tuning.ArmorPlatesHealthFactor;
                if (npc.Origin.Role != SpawnRole.Target)
                {
                    // Zielpersonen bekommen später einen Eigennamen.
                    npc.Name = c.Content.Texts.One(ArmoredName) + " " + npc.Name;
                }
            }

            HealService.Initialize(npc, health, health);
        }

        // Was der ganze Lauf ändert: Heiligabend-Modus für alle, die kämpfen, und das Stadtgedächtnis je Seite.
        private static void Toughen(FloorContext c, Npc npc)
        {
            if (!npc.IsBoss && !npc.Enemy.CanBeElite && npc.Faction != Faction.Psycho)
            {
                return;
            }

            float factor = (1f + c.Tuning.Run.HolidayHealthPerLevel * c.Run.HolidayLevel)
                * (npc.IsBoss ? 1f : CampfireService.HealthFactor(c, npc.Faction));
            if (factor != 1f)
            {
                HealService.Initialize(npc, npc.MaxHealth * factor, npc.MaxHealth * factor);
            }
        }

        private static void InstallAffixes(FloorContext c, Npc npc, IReadOnlyList<string> affixes)
        {
            if (affixes == null)
            {
                return;
            }

            foreach (string id in affixes)
            {
                AffixDef affix = c.Content.Affixes[id];
                npc.AffixList.Add(id);
                PassiveService.Install(c, npc, id, affix.Name, affix.Passives, isNew: true);
            }
        }

        /// <summary>Vermerkt, was an der Figur noch nicht programmiert ist, und lässt ihr Verhalten Anfangswerte setzen.</summary>
        private static void Prepare(FloorContext c, Npc npc)
        {
            if (npc.IsBoss)
            {
                foreach (BlockSpec attack in npc.Boss.Phases[0].Attacks)
                {
                    if (c.Blocks.BossAttack(attack) == null)
                    {
                        NotProgrammed.Add(c.Floor, npc.Kind, attack);
                    }
                }

                return;
            }

            if (npc.Enemy.Attack != null)
            {
                WeaponDef weapon = c.Content.Weapons[npc.Enemy.Attack.Weapon];
                if (c.Blocks.Weapon(weapon.Id).Attack == null)
                {
                    NotProgrammed.Add(c.Floor, npc.Kind + " mit " + weapon.Id, weapon.Behavior);
                }
            }

            Brain brain = c.Blocks.Brain(npc.Kind);
            if (brain == null)
            {
                NotProgrammed.Add(c.Floor, npc.Kind, npc.Enemy.Brain);
                return;
            }

            brain.Prepare(c, npc);
        }

        private static float SoloFactor(FloorContext c)
        {
            return c.Run.IsSolo ? c.Tuning.Enemies.SoloHealthFactor : 1f;
        }

        /// <summary>Implantate je Bruder im Schnitt: Zu zweit werden die Gegner dadurch nicht doppelt so schnell zäher.</summary>
        public static float AverageMods(FloorContext c)
        {
            int count = 0;
            int brothers = 0;
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                BrotherLoadout loadout = c.Run.LoadoutOf((BrotherId)i);
                count += loadout == null ? 0 : loadout.Mods.Count;
                brothers += loadout == null ? 0 : 1;
            }

            return MathF.Min((float)count / System.Math.Max(1, brothers), c.Tuning.Enemies.MaxCountedMods);
        }
    }
}
