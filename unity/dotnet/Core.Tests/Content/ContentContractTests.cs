using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Content
{
    /// <summary>Verträge, die jeder Inhalt einer Art erfüllen muss; neue Dateien sind ohne neuen Test dabei.</summary>
    public sealed class ContentContractTests
    {
        private ContentDb db;

        [OneTimeSetUp]
        public void LoadRealContent()
        {
            db = RealContent.Load();
        }

        // Keine Zahlen des heutigen Spiels: Eine neue, geänderte oder gestrichene Waffe ist nur eine JSON-Datei und braucht hier
        // nichts. Ob etwas fehlt, worauf sich andere Inhalte beziehen, meldet schon der Lader.
        [Test]
        public void EveryKindOfContentHasEntries()
        {
            var counts = new Dictionary<string, int>
            {
                { "weapons", db.Weapons.Count }, { "enemies", db.Enemies.Count }, { "bosses", db.Bosses.Count },
                { "classes", db.Classes.Count }, { "mods", db.Mods.Count }, { "items", db.Items.Count }, { "affixes", db.Affixes.Count },
                { "props", db.Props.Count }, { "objectives", db.Objectives.Count }, { "options", db.Options.Count },
                { "levels", db.Levels.Count }
            };
            foreach (KeyValuePair<string, int> count in counts)
            {
                Assert.That(count.Value, Is.GreaterThan(0), count.Key);
            }

            Assert.That(db.Floors.Count, Is.EqualTo(db.Tuning.Run.FloorCount));
        }

        [Test]
        public void ANewNumberInAFileReachesTheGame()
        {
            WeaponDef weapon = db.Weapons.All.First(w => w.Kind == WeaponKind.Gun);
            BossDef boss = db.Bosses.All.First();
            string damage = (weapon.Damage + 1f).ToString(CultureInfo.InvariantCulture);
            string health = (boss.Health + 1f).ToString(CultureInfo.InvariantCulture);
            ContentLoadResult harder = ContentLoader.Load(RealContent.WithField("weapons/" + weapon.Id + ".json", "damage", damage));
            Assert.That(harder.Problems.Format(), Is.Empty);
            Assert.That(harder.Db.Weapons[weapon.Id].Damage, Is.EqualTo(weapon.Damage + 1f).Within(0.001f));
            ContentLoadResult tougher = ContentLoader.Load(RealContent.WithField("bosses/" + boss.Id + ".json", "health", health));
            Assert.That(tougher.Problems.Format(), Is.Empty);
            Assert.That(tougher.Db.Bosses[boss.Id].Health, Is.EqualTo(boss.Health + 1f).Within(0.001f));
        }

        [Test]
        public void EveryWeaponHasPictureSoundAndText()
        {
            foreach (WeaponDef weapon in db.Weapons.All)
            {
                Assert.That(db.Sprites.Contains(weapon.Icon), Is.True, weapon.Id);
                Assert.That(db.Sounds.Contains(weapon.Sound), Is.True, weapon.Id);
                Assert.That(weapon.Description, Is.Not.Empty, weapon.Id);
                Assert.That(weapon.Description, Does.Not.Contain("{"), weapon.Id);

                // Nur wer mit leeren Händen kämpft (Nahkampf der Stufe 0), hat kein eigenes Bild in der Hand.
                bool isBareHanded = weapon.Kind == WeaponKind.Melee && weapon.Tier == 0;
                Assert.That(db.Sprites.Contains(weapon.HandSprite) || isBareHanded, Is.True, weapon.Id);
            }
        }

        // Die Bänder sind Balance und stehen in tuning/combat.json (sustainedDamageByTier).
        [Test]
        public void SustainedDamageStaysInTheBandOfItsTier()
        {
            // Betäubungswaffen sollen nicht töten, sondern einschläfern.
            foreach (WeaponDef weapon in db.Weapons.All.Where(w => w.DamageType != DamageType.Tranq))
            {
                Assert.That(weapon.Tier, Is.LessThan(db.Tuning.Combat.SustainedDamageByTier.Count), weapon.Id);
                IReadOnlyList<float> band = db.Tuning.Combat.SustainedDamageByTier[weapon.Tier];
                Assert.That(weapon.SustainedDamagePerSecond, Is.InRange(band[0], band[1]),
                    weapon.Id + ": Schaden je Sekunde samt Nachladen passt nicht zur Stufe " + weapon.Tier);
            }
        }

        [Test]
        public void EveryEnemyKeepsTheCalmLimits()
        {
            CalmTuning calm = db.Tuning.Calm;
            foreach (EnemyDef enemy in db.Enemies.All)
            {
                Assert.That(enemy.SpeedPxPerSecond, Is.AtMost(calm.MaxSpeedPxPerSecond), enemy.Id);
                if (enemy.Attack == null)
                {
                    continue;
                }

                Assert.That(enemy.Attack.PauseMinSeconds, Is.AtLeast(calm.MinAttackPauseSeconds), enemy.Id);
                EnemyShotDef shot = enemy.Attack.Shot;
                Assert.That(enemy.Attack.WindupSeconds,
                    Is.AtLeast(shot == null ? calm.MinMeleeWindupSeconds : calm.MinRangedWindupSeconds), enemy.Id);
                if (shot != null)
                {
                    Assert.That(shot.ProjectileSpeedPxPerSecond, Is.AtMost(calm.MaxProjectileSpeedPxPerSecond), enemy.Id);
                    Assert.That(shot.ProjectileRangePx, Is.AtMost(calm.MaxProjectileRangePx), enemy.Id);
                    Assert.That(shot.ProjectilesPerShot, Is.AtMost(calm.MaxProjectilesPerShot), enemy.Id);
                }
            }
        }

        // Die Grenzen stehen absichtlich noch einmal hier: Wer calm.json lockert, soll es merken (W-10).
        [Test]
        public void TheCalmLimitsThemselvesAreNotLoosened()
        {
            CalmTuning calm = db.Tuning.Calm;
            Assert.That(calm.MaxProjectileSpeedPxPerSecond, Is.AtMost(285f));
            Assert.That(calm.MaxProjectileRangePx, Is.AtMost(430f));
            Assert.That(calm.MinRangedWindupSeconds, Is.AtLeast(0.72f));
            Assert.That(calm.MinMeleeWindupSeconds, Is.AtLeast(0.46f));
            Assert.That(calm.MinAttackPauseSeconds, Is.AtLeast(1.05f));
            Assert.That(calm.MaxSpeedPxPerSecond, Is.AtMost(250f));
            Assert.That(calm.MinBossRecoverySeconds, Is.AtLeast(1.2f));
            Assert.That(calm.MaxBossHelpers, Is.AtMost(4));
        }

        [Test]
        public void EveryBossAttackIsAnnouncedAndFollowedByRest()
        {
            CalmTuning calm = db.Tuning.Calm;
            foreach (BossDef boss in db.Bosses.All)
            {
                foreach (BlockSpec attack in boss.Phases.SelectMany(phase => phase.Attacks))
                {
                    string name = boss.Id + " " + attack.TypeName;
                    Assert.That(attack.Number("announceSeconds") + attack.NumberOr("fuseSeconds", 0f),
                        Is.AtLeast(calm.MinBossAnnounceSeconds), name);
                    Assert.That(attack.Number("recoverySeconds"), Is.AtLeast(calm.MinBossRecoverySeconds), name);
                    Assert.That(attack.NumberOr("projectileSpeedPxPerSecond", 0f), Is.AtMost(calm.MaxProjectileSpeedPxPerSecond), name);
                    Assert.That(attack.NumberOr("projectileRangePx", 0f), Is.AtMost(calm.MaxProjectileRangePx), name);
                }
            }
        }

        [Test]
        public void EveryFloorHasLevelsWithKnownEnemies()
        {
            foreach (FloorDef floor in db.Floors.All)
            {
                Assert.That(floor.Levels, Is.Not.Empty, floor.Id);
                foreach (string id in floor.Levels)
                {
                    LevelDef level = db.Levels[id];
                    Assert.That(level.Floor, Is.EqualTo(floor.Number), id);
                    foreach (LevelSpawn spawn in level.Spawns)
                    {
                        bool isBoss = spawn.Kind == floor.Boss;
                        bool isKnown = isBoss ? db.Bosses.Contains(spawn.Kind) : db.Enemies.Contains(spawn.Kind);
                        Assert.That(isKnown, Is.True, id + " " + spawn.Id);
                        Assert.That(isBoss || floor.EnemyMix.ContainsKey(spawn.Kind), Is.True, floor.Id + " " + spawn.Kind);
                    }
                }
            }
        }

        [Test]
        public void EveryBossHasItsOwnFloor()
        {
            string[] onFloors = db.Floors.All.Select(floor => floor.Boss).Where(boss => boss.Length > 0).ToArray();
            Assert.That(onFloors, Is.EquivalentTo(db.Bosses.Ids));
        }

        [Test]
        public void EveryLevelUsesOnlyKnownProps()
        {
            foreach (LevelDef level in db.Levels.All)
            {
                foreach (LevelProp prop in level.Props)
                {
                    Assert.That(db.Props.Contains(prop.Kind), Is.True, level.Id + " " + prop.Id);
                    Assert.That(prop.Variant, Is.LessThan(db.Props[prop.Kind].Sprites.Count), level.Id + " " + prop.Id);
                }
            }
        }

        [Test]
        public void EveryDescriptionIsFilled()
        {
            IEnumerable<KeyValuePair<string, string>> texts = db.Mods.All.Select(d => Pair(d, d.Description))
                .Concat(db.Items.All.Select(d => Pair(d, d.Description)))
                .Concat(db.Affixes.All.Select(d => Pair(d, d.Description)))
                .Concat(db.Classes.All.Select(d => Pair(d, d.AbilityDescription)))
                .Concat(db.Classes.All.Where(d => d.Passives.Count > 0).Select(d => Pair(d, d.PassiveDescription)));
            foreach (KeyValuePair<string, string> text in texts)
            {
                Assert.That(text.Value, Is.Not.Empty, text.Key);
                Assert.That(text.Value.Replace("{key:", ""), Does.Not.Contain("{"), text.Key);
            }
        }

        // Prüft W-19 an einem Beispiel mit Zahl: Der Text zieht den Wert, statt ihn abzuschreiben.
        [Test]
        public void DescriptionFollowsTheValue()
        {
            string before = ((int)db.Items["medkit"].Use.Number("health")).ToString();
            string after = before == "41" ? "42" : "41";
            ContentLoadResult result = ContentLoader.Load(RealContent.WithField("items/medkit.json", "health", after));
            Assert.That(result.Problems.Format(), Is.Empty);
            Assert.That(db.Items["medkit"].Description, Does.Contain(before));
            Assert.That(result.Db.Items["medkit"].Description, Does.Contain(after).And.Not.Contain(before));
        }

        [Test]
        public void EveryTrackLiesInTheMusicFolder()
        {
            string music = Path.Combine(RealContent.UnityRoot, "..", "music");
            foreach (MusicTrackDef track in db.Music.Tracks.All)
            {
                Assert.That(File.Exists(Path.Combine(music, track.File)), Is.True, track.File);
            }
        }

        private static KeyValuePair<string, string> Pair(Def def, string text)
        {
            return new KeyValuePair<string, string>(def.ToString(), text);
        }
    }
}
