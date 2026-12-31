using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft den Schießstand: Jede tödliche Waffe besiegt dort ihr Ziel, und mehr Leben kostet mehr Zeit.</summary>
    public sealed class WeaponTrialTests
    {
        private static IEnumerable<string> Lethal => TestContent.Real.Weapons.All
            .Where(weapon => weapon.DamageType != DamageType.Tranq).Select(weapon => weapon.Id);

        [TestCaseSource(nameof(Lethal))]
        public void EveryLethalWeaponFellsOneWeakEnemy(string weapon)
        {
            var trial = new WeaponTrial(TestContent.Real, 1);
            Assert.That(trial.SecondsPerKill(weapon, WeakestEnemy(), 1), Is.InRange(0.001f, 30f));
        }

        [Test]
        public void ImplantsMakeTheTargetsTougher()
        {
            string weapon = TestContent.Real.Weapons.All.First(w => w.Kind == WeaponKind.Gun && w.HasEndlessAmmo).Id;
            float plain = new WeaponTrial(TestContent.Real, 1).SecondsPerKill(weapon, WeakestEnemy(), 1);
            float late = new WeaponTrial(TestContent.Real, 1, modsPerBrother: 99).SecondsPerKill(weapon, WeakestEnemy(), 1);
            Assert.That(late, Is.LessThan(0f).Or.GreaterThan(plain));
        }

        /// <summary>Die Ausrüstung des Schützen wirkt wirklich; das Leben der Ziele bleibt hier gleich.</summary>
        [Test]
        public void ImplantsOfTheShooterMakeHimFaster()
        {
            float plain = new WeaponTrial(TestContent.Real, 5).SecondsPerKill("smg", "guard", 3);
            float equipped = new WeaponTrial(TestContent.Real, 5, shooterMods: new[] { "crit" }).SecondsPerKill("smg", "guard", 3);
            Assert.That(plain, Is.GreaterThan(0f));
            Assert.That(equipped, Is.InRange(0.001f, plain * 0.97f));
        }

        private static string WeakestEnemy()
        {
            return TestContent.Real.Enemies.All.Where(enemy => enemy.Attack != null && enemy.Body == BodyKind.Flesh)
                .OrderBy(enemy => enemy.Health).First().Id;
        }
    }
}
