using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.Weapons;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Weapons
{
    /// <summary>Rüstet Kai mit einer echten Waffe aus und hält ein Ziel an seinem Platz.</summary>
    internal static class Range
    {
        public static readonly string[] Hall =
        {
            "####################", "#..................#", "#..................#", "#..A....n..........#",
            "#..................#", "#..................#", "####################"
        };

        /// <summary>Halle mit Kai und einem Cyberpsycho, der sich nicht rührt; Kai trägt nur diese Waffe.</summary>
        public static TestWorld With(string weapon, params string[] rows)
        {
            var world = new TestWorld(new TestMap(rows.Length == 0 ? Hall : rows));
            Equip(world, weapon);
            return world;
        }

        public static void Equip(TestWorld world, string id)
        {
            WeaponDef weapon = TestContent.Db.Weapons[id];
            if (weapon.Kind == WeaponKind.Melee)
            {
                world.Big.Weapons.Melee = weapon;
                return;
            }

            world.Big.Weapons.GunList.Clear();
            world.Big.Weapons.GunList.Add(new WeaponSlot(weapon));
            world.Big.Weapons.ActiveGun = 0;
        }

        public static Buttons ButtonOf(string id)
        {
            return TestContent.Db.Weapons[id].Kind == WeaponKind.Melee ? Buttons.Melee : Buttons.Fire;
        }

        /// <summary>Hält die Taste auf ein Ziel, das nach jedem Schritt an seinen Platz zurückkehrt und nie stirbt.</summary>
        public static void AttackPinned(TestWorld world, string id, Npc target, float distance, float seconds, Func<bool> until)
        {
            Buttons button = ButtonOf(id);
            for (int i = 0; i < seconds * Sim.TickRate && !until(); i++)
            {
                Vec2 place = world.Spot('A') + Vec2.Right * distance;
                MotionService.Teleport(world.Big, world.Spot('A'));
                MotionService.Teleport(target, place);
                target.Health = target.MaxHealth;
                AttackDirector.CancelAll(world.Context, target.Id);
                world.Big.InvulnerableLeft = 1f;
                world.Step(1, Inputs.AimAt(place, button, i == 0 ? button : Buttons.None));
            }
        }

        public static IEnumerable<SimEvent> HitsBy(TestWorld world, int targetId)
        {
            return world.Events.Where(e => e.Kind == SimEventKind.Hit && e.SourceId == world.Big.Id && e.TargetId == targetId);
        }
    }

    /// <summary>
    /// Der Vertrag jeder echten Waffe: Sie löst aus, trifft, verbraucht Munition, lädt nach, schießt so schnell wie
    /// eingetragen und bleibt im Schadensband ihrer Stufe.
    /// </summary>
    public sealed class WeaponContractTests
    {
        private static IEnumerable<string> All => TestContent.Real.Weapons.All.Select(weapon => weapon.Id);
        private static IEnumerable<string> Guns => TestContent.Real.Weapons.All.Where(w => w.Kind == WeaponKind.Gun).Select(w => w.Id);

        [Test]
        public void EveryWeaponIsProgrammed()
        {
            foreach (string id in All)
            {
                Assert.That(TestContent.Blocks.Weapon(id).IsProgrammed, Is.True, id);
            }
        }

        [TestCaseSource(nameof(All))]
        public void HitsATargetWithinItsRange(string id)
        {
            TestWorld world = Range.With(id);
            Npc target = world.Npc;
            Attack attack = TestContent.Blocks.Weapon(id).Attack;
            float distance = MathF.Min(attack.RangePx * 0.6f, 280f);
            Range.AttackPinned(world, id, target, distance, 5f, () => Range.HitsBy(world, target.Id).Any());
            Assert.That(Range.HitsBy(world, target.Id).Any(), Is.True);
            WeaponDef weapon = TestContent.Db.Weapons[id];
            Assert.That(world.CountEvents(weapon.Kind == WeaponKind.Gun ? SimEventKind.Shot : SimEventKind.Swing), Is.GreaterThan(0));
        }

        [TestCaseSource(nameof(All))]
        public void RealRateIsTheRateInTheFile(string id)
        {
            TestWorld world = Range.With(id, "####################", "#..................#", "#.........A........#", "#..................#",
                "####################");
            WeaponDef weapon = TestContent.Db.Weapons[id];
            const int seconds = 12;
            for (int i = 0; i < seconds * Sim.TickRate; i++)
            {
                WeaponState weapons = world.Big.Weapons;
                weapons.Active.Magazine = weapons.Active.Def.MagazineSize;
                weapons.Heat = 0f;
                world.Big.InvulnerableLeft = 1f;
                world.Step(1, Inputs.AimAt(world.Big.Pos + Vec2.Right * 200f, Range.ButtonOf(id)));
            }

            int count = world.CountEvents(weapon.Kind == WeaponKind.Gun ? SimEventKind.Shot : SimEventKind.Swing);
            float charge = TestContent.Blocks.Weapon(id).Attack.ChargeSeconds;
            Assert.That(count, Is.EqualTo((seconds - charge) * weapon.AttacksPerSecond).Within(1.5f));
        }

        [TestCaseSource(nameof(Guns))]
        public void UsesAmmunitionAndReloads(string id)
        {
            TestWorld world = Range.With(id);
            WeaponSlot gun = world.Big.Weapons.Active;
            gun.Magazine = 1;
            int reserve = gun.Reserve;
            PlayerCommand fire = Inputs.AimAt(world.Spot('A') - Vec2.Right * 60f, Buttons.Fire);
            Assert.That(world.StepUntil(() => gun.Magazine == 0, 2f, fire), Is.True, "Der Schuss kostet Munition.");
            world.Step();
            Assert.That(gun.ReloadTotal, Is.EqualTo(gun.Def.ReloadSeconds));
            Assert.That(world.StepUntil(() => gun.Magazine > 0, gun.Def.ReloadSeconds + 0.1f), Is.True);
            int loaded = System.Math.Min(gun.Def.MagazineSize, gun.Def.HasEndlessAmmo ? int.MaxValue : reserve);
            Assert.That(gun.Magazine, Is.EqualTo(loaded));
            Assert.That(gun.Reserve, Is.EqualTo(gun.Def.HasEndlessAmmo ? reserve : reserve - loaded));
        }

        [TestCaseSource(nameof(All))]
        public void DamagePerSecondLiesInTheBandOfItsTier(string id)
        {
            WeaponDef weapon = TestContent.Real.Weapons[id];
            if (weapon.DamageType == DamageType.Tranq)
            {
                Assert.That(weapon.OnHit.Count, Is.GreaterThan(0), "Wer kaum Schaden macht, muss etwas anderes können.");
                return;
            }

            IReadOnlyList<float> band = TestContent.Real.Tuning.Combat.SustainedDamageByTier[weapon.Tier];
            Assert.That(weapon.SustainedDamagePerSecond, Is.InRange(band[0], band[1]));
        }

        [Test]
        public void PreviewCountsBonusesLikeTheRealAttack()
        {
            TestWorld world = Range.With(TestContent.Gun);
            WeaponDef weapon = world.Big.Weapons.Active.Def;
            TuningSet tuning = world.Context.Tuning;
            Assert.That(DamagePreview.PerAttack(world.Floor, tuning, world.Big, weapon), Is.EqualTo(weapon.Damage).Within(0.01f));
            world.Big.Inventory.WineLeft = 10f;
            world.Big.Inventory.WineDamageFactor = 1.5f;
            float expected = DamagePreview.PerAttack(world.Floor, tuning, world.Big, weapon);
            Assert.That(expected, Is.EqualTo(weapon.Damage * 1.5f).Within(0.01f));
            world.MakeFight(world.Npc, world.Big);
            world.StepUntil(() => world.CountEvents(SimEventKind.Hit) > 0, 2f, Inputs.AimAt(world.Npc.Pos, Buttons.Fire));
            Assert.That(world.Events.First(e => e.Kind == SimEventKind.Hit).Amount, Is.EqualTo(expected).Within(0.01f));
            world.Big.Inventory.WineDamageFactor = 100f;
            Assert.That(DamagePreview.PerAttack(world.Floor, tuning, world.Big, weapon),
                Is.EqualTo(weapon.Damage * tuning.Combat.MaxDamageFactor).Within(0.01f), "Der Deckel gilt auch in der Vorschau.");
        }
    }
}
