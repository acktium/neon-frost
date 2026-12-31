using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>
    /// Prüft die Verstärkung über den ganzen Schritt, ohne die Alarmuhr anzufassen: welche Waffen sie rufen, dass sie es sagt,
    /// wenn sie keinen Eingang findet, und dass ein von selbst endender Alarm sie abbestellt.
    /// </summary>
    public sealed class ReinforcementStageTests
    {
        private const float LongestSeconds = 25f;

        // Ein Raum ohne zweiten Eingang: Niemand kann außer Sicht erscheinen.
        private static readonly string[] Closed =
        {
            "############", "#..........#", "#.A........#", "#..........#", "############"
        };

        [Test]
        public void ItSaysOnceThatItKeepsSearchingAndIsCalledOffWhenTheAlarmEnds()
        {
            TestWorld world = Room(Closed);
            CallByExplosions(world);
            AlarmTuning tuning = world.Context.Tuning.Alarm;
            world.Step((int)((tuning.ReinforcementEtaSeconds + 0.5f) * Sim.TickRate));
            Assert.That(Stages(world), Is.EqualTo(new[] { "soon", "searching" }), "Sonst wäre die Uhr abgelaufen und nichts geschähe.");
            world.Step((int)(12f * Sim.TickRate));
            Assert.That(Stages(world), Is.EqualTo(new[] { "soon", "searching", "cancelled" }));
            Assert.That(world.Floor.Npcs, Is.Empty);
        }

        [Test]
        public void MeleeWeaponsNeverCallAndTheSubmachineGunDoesAfterAboutNineSeconds()
        {
            foreach (WeaponDef weapon in TestContent.Real.Weapons.All.Where(entry => entry.Kind == WeaponKind.Melee))
            {
                Assert.That(SecondsUntilCall(weapon), Is.EqualTo(float.MaxValue), weapon.Id);
            }

            Assert.That(SecondsUntilCall(TestContent.Real.Weapons["smg"]), Is.EqualTo(8.6f).Within(0.6f));
        }

        [Test]
        public void EveryGunCallsOnlyIfItIsLoud()
        {
            float loud = TestContent.Real.Tuning.Alarm.ReinforcementMinNoiseRadiusPx;
            foreach (WeaponDef weapon in TestContent.Real.Weapons.All.Where(entry => entry.Kind != WeaponKind.Melee
                && entry.NoiseRadiusPx < loud && !entry.OnHit.Any() && !IsExplosive(entry)))
            {
                Assert.That(SecondsUntilCall(weapon), Is.EqualTo(float.MaxValue), weapon.Id);
            }
        }

        private static bool IsExplosive(WeaponDef weapon)
        {
            return weapon.DamageType == DamageType.Explosive;
        }

        // Dauerfeuer mit gehaltener Taste und immer vollem Magazin, durch alle Systeme eines Schritts.
        private static float SecondsUntilCall(WeaponDef weapon)
        {
            TestWorld world = Room(Closed);
            WeaponState weapons = world.Big.Weapons;
            bool isMelee = weapon.Kind == WeaponKind.Melee;
            if (isMelee)
            {
                weapons.Melee = weapon;
            }
            else
            {
                weapons.GunList[weapons.ActiveGun] = new WeaponSlot(weapon);
            }

            PlayerCommand hold = Inputs.AimAt(world.Big.Pos + new Core.Math.Vec2(300f, 0f), held: isMelee ? Buttons.Melee : Buttons.Fire);
            for (int i = 0; i < LongestSeconds * Sim.TickRate; i++)
            {
                world.Big.InvulnerableLeft = 1f;
                weapons.Active.Magazine = weapons.Active.Def.MagazineSize;
                world.Step(1, hold);
                if (world.CountEvents(SimEventKind.Reinforcement) > 0)
                {
                    return i / (float)Sim.TickRate;
                }
            }

            return float.MaxValue;
        }

        private static TestWorld Room(string[] rows)
        {
            var world = new TestWorld(new TestMap(rows) { RestrictedTiles = "1, 1, 10, 3" }, floor: 6);
            world.Step();
            return world;
        }

        private static void CallByExplosions(TestWorld world)
        {
            Assert.That(world.StepUntil(() =>
            {
                NoiseService.Make(world.Context, world.Big.Pos, 700f, world.Big.Id, cause: NoiseCause.Explosion);
                return world.CountEvents(SimEventKind.Reinforcement) > 0;
            }, 2f), Is.True);
        }

        private static string[] Stages(TestWorld world)
        {
            return world.Events.Where(happened => happened.Kind == SimEventKind.ReinforcementStage).Select(happened => happened.Key)
                .ToArray();
        }
    }
}
