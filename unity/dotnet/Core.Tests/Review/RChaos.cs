using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Tests.Review
{
    /// <summary>
    /// Zwei unberechenbare Brüder: zufällige Ausrüstung, alle Tasten, dazu Versetzen, Zustände, Geld und Aufstehen, damit in
    /// kurzer Zeit die ganze Karte und jeder Baustein drankommt. Alles aus einer Startzahl, also wiederholbar.
    /// </summary>
    internal sealed class RChaos
    {
        private const int ButtonCount = 12;
        private const int TeleportEvery = 420;
        private const int TroubleEvery = 97;

        private readonly ContentDb content = TestContent.Real;
        private readonly Rng rng;
        private readonly PlayerCommand[] current = new PlayerCommand[RunState.BrotherCount];
        private readonly int[] holdLeft = new int[RunState.BrotherCount];
        private int steps;

        public RChaos(string level, ulong seed, bool isSolo = false)
        {
            // Die Karte zählt mit, sonst spielten alle Karten mit derselben Klasse und Ausrüstung.
            ulong place = 0UL;
            foreach (char sign in level)
            {
                place = unchecked(place * 31UL + sign);
            }

            rng = new Rng(seed + place * 1009UL, 77UL);
            string[] classes = content.Classes.Ids.ToArray();
            var options = new RunOptions(keepTogether: rng.Chance(0.3f), aimAssistFactor: rng.Range(0f, 2f));
            var setup = new RunSetup(seed, rng.Pick(classes), isSolo ? "" : rng.Pick(classes), options,
                level.Length > 0 ? content.Levels[level].Floor : 1, level);
            Session = GameSession.StartRun(content, setup);
            Outfit();
        }

        public GameSession Session { get; }

        /// <summary>Ein Schritt samt Störung; Eingriffe geschehen immer zwischen zwei Schritten.</summary>
        public void Step()
        {
            steps++;
            if (steps % TroubleEvery == 0)
            {
                Trouble(Session.Context);
            }

            if (steps % TeleportEvery == 0)
            {
                Scatter(Session.Context);
            }

            Session.Step(new TickInput(Next(0), Next(1)));
        }

        private void Outfit()
        {
            FloorContext c = Session.Context;
            WeaponDef[] guns = content.Weapons.All.Where(weapon => weapon.Kind == WeaponKind.Gun).ToArray();
            WeaponDef[] melee = content.Weapons.All.Where(weapon => weapon.Kind == WeaponKind.Melee).ToArray();
            foreach (Player player in c.Floor.Players)
            {
                player.Weapons.GunList.Clear();
                for (int i = 0; i < WeaponState.MaxGuns; i++)
                {
                    WeaponDef gun = rng.Pick(guns);
                    if (player.Weapons.GunList.All(slot => slot.Def != gun))
                    {
                        player.Weapons.GunList.Add(new WeaponSlot(gun) { Magazine = gun.MagazineSize, Reserve = gun.FullReserve });
                    }
                }

                player.Weapons.ActiveGun = 0;
                player.Weapons.Melee = rng.Pick(melee);
                foreach (ItemDef item in content.Items.All)
                {
                    Items.Pockets.Give(player, item.Id, 6);
                }

                foreach (ModDef mod in content.Mods.All.Where(mod => rng.Chance(0.35f)))
                {
                    PassiveService.InstallMod(c, player, mod, isNew: true);
                }
            }
        }

        // Was im Spiel nur selten zusammentrifft: Zustände mitten in der Ansage, Tod, Explosion, Geld, Aufstehen.
        private void Trouble(FloorContext c)
        {
            foreach (Player player in c.Floor.Players)
            {
                if (player.IsDowned && rng.Chance(0.5f))
                {
                    HealService.Revive(c, player, 0.7f, 0f, 0, "revive");
                }

                if (rng.Chance(0.15f))
                {
                    StatusService.Start(c, player, (StatusKind)rng.RangeInt(0, 6), 1f, 0, SourceSide.Npc);
                }
            }

            CreditService.Earn(c, 40, c.Floor.PlayerList[0]);
            foreach (Npc npc in c.Floor.Npcs.Where(npc => AttackDirector.HasRight(c.Floor, npc.Id)).ToArray())
            {
                int what = rng.RangeInt(0, 5);
                if (what == 0)
                {
                    StatusService.Start(c, npc, (StatusKind)rng.RangeInt(0, 6), 1f, 0, SourceSide.Brother);
                }
                else if (what == 1)
                {
                    DamageService.Apply(c, npc, new HitRequest { Damage = 5000f, Side = SourceSide.Brother, Pos = npc.Pos,
                        SourceId = c.Floor.PlayerList[0].Id, Direction = Vec2.Right, Knockback = 900f });
                }
            }

            if (rng.Chance(0.2f))
            {
                ZoneService.Explode(c, new BlastRequest { Pos = rng.Pick(c.Floor.PlayerList).Pos + new Vec2(90f, 0f), Radius = 120f,
                    Damage = 20f, Side = SourceSide.World });
            }
        }

        private void Scatter(FloorContext c)
        {
            LevelRoom[] rooms = c.Floor.Level.Rooms.ToArray();
            foreach (Player player in c.Floor.Players)
            {
                TileRect tiles = rng.Pick(rooms).Tiles;
                var wish = new Vec2(tiles.X + rng.Range(0f, tiles.Width), tiles.Y + rng.Range(0f, tiles.Height)) * c.Map.TileSize;
                float radius = MotionService.CollisionRadius(c.Tuning, player) + 1f;
                if (!player.IsDowned && FreeSpot.TryFind(c.Floor, wish, radius, out Vec2 spot))
                {
                    MotionService.Teleport(player, spot);
                }
            }
        }

        private PlayerCommand Next(int brother)
        {
            holdLeft[brother]--;
            if (holdLeft[brother] > 0)
            {
                current[brother] = Inputs.WithoutPresses(current[brother]);
                return current[brother];
            }

            holdLeft[brother] = rng.RangeInt(1, 50);
            Buttons pressed = Buttons.None;
            for (int i = 0; i < ButtonCount; i++)
            {
                pressed |= rng.Chance(0.22f) ? (Buttons)(1 << i) : Buttons.None;
            }

            Vec2 move = rng.Chance(0.8f) ? Vec2.FromAngle(rng.Range(0f, MathUtil.TwoPi)) * rng.Range(0f, 1.5f) : Vec2.Zero;
            Player player = Session.Floor?.PlayerOf((BrotherId)brother);
            if (player == null || rng.Chance(0.3f))
            {
                current[brother] = new PlayerCommand(move, move, false, pressed, pressed);
                return current[brother];
            }

            // Meist auf die nächste Figur, manchmal genau auf sich selbst: Dort hat die Richtung keine Länge.
            Npc near = Session.Floor.Npcs.OrderBy(npc => Vec2.Distance(npc.Pos, player.Pos)).FirstOrDefault();
            Vec2 aim = near == null || rng.Chance(0.2f) ? player.Pos : near.Pos;
            pressed |= rng.Chance(0.6f) ? Buttons.Fire : Buttons.None;
            current[brother] = new PlayerCommand(move, aim, true, pressed, pressed);
            return current[brother];
        }
    }
}
