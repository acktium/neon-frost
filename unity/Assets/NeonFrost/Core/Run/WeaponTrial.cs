using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Schießstand: Kai bekämpft mit einer Waffe mehrere gleiche Gegner nacheinander, die stehen und sich nicht wehren. Es
    /// rechnet das echte Spiel; darum zählen Magazin, Nachladen, Aufladen und Überhitzung von selbst mit.
    /// </summary>
    public sealed class WeaponTrial
    {
        private const float MaxSeconds = 30f;
        private const float MeleeDistancePx = 44f;
        private const float GunDistancePx = 150f;
        private const float FarDistancePx = 300f;
        private const float GunRangeFraction = 0.7f;
        private const int Directions = 16;

        // Ein Ziel, das nie fertig denkt, greift nicht an; es ist trotzdem im Kampf und damit nicht überrascht.
        private const float NeverSeconds = 9f;

        private readonly ContentDb content;
        private readonly BlockLibrary blocks;
        private readonly int floor;
        private readonly int modsPerBrother;
        private readonly string classId;
        private readonly IReadOnlyList<string> shooterMods;

        /// <param name="floor">Ebene ab 1; sie bestimmt das Leben der Gegner.</param>
        /// <param name="modsPerBrother">So viele Implantate je Bruder zählen für das Leben der Gegner, wirken aber nicht.</param>
        /// <param name="shooterMods">Kennungen aus mods, die Kai wirklich trägt; für das Leben der Gegner zählen sie nicht mit.</param>
        public WeaponTrial(ContentDb content, int floor, int modsPerBrother = 0, string classId = "runner",
            IReadOnlyList<string> shooterMods = null)
        {
            this.content = content;
            this.floor = floor;
            this.modsPerBrother = modsPerBrother;
            this.classId = classId;
            this.shooterMods = shooterMods ?? Array.Empty<string>();
            blocks = new BlockLibrary(content);
        }

        /// <summary>Sekunden je besiegtem Gegner im Schnitt; -1, wenn es in 30 Sekunden nicht gelang.</summary>
        public float SecondsPerKill(string weapon, string enemy, int kills)
        {
            WeaponDef def = content.Weapons[weapon];
            if (def.Kind == WeaponKind.Melee)
            {
                return Measure(def, enemy, kills, MeleeDistancePx);
            }

            // Geworfene Granaten fliegen über nahe Ziele hinweg; solche Waffen dürfen es von weiter weg noch einmal versuchen.
            float far = blocks.Weapon(weapon).Attack.RangePx * GunRangeFraction;
            float seconds = Measure(def, enemy, kills, MathF.Min(GunDistancePx, far));
            return seconds < 0f && far > GunDistancePx ? Measure(def, enemy, kills, MathF.Min(FarDistancePx, far)) : seconds;
        }

        private float Measure(WeaponDef def, string enemy, int kills, float distance)
        {
            var events = new List<SimEvent>();
            FloorContext c = BuildStand(events, def);
            Player player = c.Floor.PlayerList[0];
            Vec2 place = player.Pos;
            if (!TryFindDirection(c.Floor, place, distance, out Vec2 way))
            {
                return -1f;
            }

            bool isMelee = def.Kind == WeaponKind.Melee;
            Vec2 spot = place + way * distance;
            Buttons button = isMelee ? Buttons.Melee : Buttons.Fire;
            Npc target = null;
            int done = 0;
            while (c.Floor.Time < MaxSeconds)
            {
                if (target == null || !target.IsStanding)
                {
                    done += target == null ? 0 : 1;
                    if (done >= kills)
                    {
                        return c.Floor.Time / kills;
                    }

                    target = PlaceTarget(c, enemy, spot, player);
                }

                Hold(c, player, place, target, spot);
                var command = new PlayerCommand(Vec2.Zero, target.Pos, true, button, button);
                c.Input = new TickInput(command, default);
                events.Clear();
                c.Floor.Tick++;
                Pipeline.Step(c);
            }

            return -1f;
        }

        private FloorContext BuildStand(List<SimEvent> events, WeaponDef weapon)
        {
            var run = new RunState(1UL, new RunOptions()) { Floor = floor, Level = FloorBuilder.FloorOf(content, floor).Levels[0] };
            foreach (BrotherId brother in new[] { BrotherId.Big, BrotherId.Small })
            {
                BrotherLoadout loadout = LoadoutService.CreateStart(content, brother, classId);
                for (int i = 0; brother == BrotherId.Big && i < shooterMods.Count; i++)
                {
                    LoadoutService.AddMod(content, loadout, shooterMods[i]);
                }

                run.SetLoadout(loadout);
            }

            FloorContext c = FloorBuilder.Build(content, blocks, run, events);

            // Nichts darf in der Schusslinie stehen und niemand sich einmischen. Milo zählt nur für das Leben der Gegner.
            c.Floor.NpcList.Clear();
            c.Floor.PropList.RemoveAll(prop => prop.Id != c.Floor.Elevator.PropId);
            c.Floor.PropGrid = new PropGrid(c.Floor.Map, c.Floor.PropList);
            c.Floor.PickupList.Clear();
            c.Floor.ObjectiveList.Clear();
            c.Floor.PlayerList.RemoveAt(1);
            WeaponState weapons = c.Floor.PlayerList[0].Weapons;
            if (weapon.Kind == WeaponKind.Melee)
            {
                weapons.Melee = weapon;
                return c;
            }

            weapons.GunList.Clear();
            weapons.GunList.Add(new WeaponSlot(weapon));
            weapons.ActiveGun = 0;
            return c;
        }

        private Npc PlaceTarget(FloorContext c, string enemy, Vec2 spot, Player player)
        {
            Npc npc = Spawner.Spawn(c, enemy, new NpcOrigin(spot));
            float mods = MathF.Min(modsPerBrother, c.Tuning.Enemies.MaxCountedMods);
            float health = npc.MaxHealth * (1f + c.Tuning.Enemies.HealthPerMod * mods);
            HealService.Initialize(npc, health, health);
            c.Floor.NewNpcs.Remove(npc);
            c.Floor.NpcList.Add(npc);
            npc.Brain.IsProvoked = true;
            npc.Brain.Mood = NpcMood.Combat;
            npc.Brain.TargetId = player.Id;
            return npc;
        }

        private static void Hold(FloorContext c, Player player, Vec2 place, Npc target, Vec2 spot)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                npc.Removed |= npc != target && npc.IsStanding;
            }

            MotionService.Teleport(player, place);
            MotionService.Teleport(target, spot);
            AttackDirector.CancelAll(c, target.Id);
            target.Brain.ReactionLeft = NeverSeconds;
            player.InvulnerableLeft = 1f;
        }

        private static bool TryFindDirection(FloorState floor, Vec2 from, float distance, out Vec2 way)
        {
            // Etwas Platz dahinter, damit das Ziel nicht in der Wand steht.
            const float SpareLengthPx = 30f;
            const float BodyPx = 14f;
            for (int i = 0; i < Directions; i++)
            {
                way = Vec2.FromAngle(MathUtil.TwoPi * i / Directions);
                if (SweepTest.IsClear(floor, from, from + way * (distance + SpareLengthPx), BodyPx, false, canOpenLocked: false))
                {
                    return true;
                }
            }

            way = Vec2.Zero;
            return false;
        }
    }
}
