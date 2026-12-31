using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Tests.Content;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Support
{
    /// <summary>
    /// Hält die Inhalte für Regeltests: alle echten Dateien (je Ebene eine Karte) und dazu künstliche mit runden Zahlen.
    /// Tests nehmen die künstlichen, damit eine Balanceänderung keinen Test umwirft. Einmal je Testlauf geladen.
    /// </summary>
    internal static class TestContent
    {
        /// <summary>
        /// Projektilwaffe ohne Streuung: 10 Schaden, 10 Schuss je Sekunde, 5 im Magazin, 1 s Nachladen, 600 px/s, 480 px
        /// weit.
        /// </summary>
        public const string Gun = "test_gun";

        /// <summary>Wie Gun, aber mit 7 Schuss samt Magazin und zwei Abprallern.</summary>
        public const string BouncingGun = "test_bouncing_gun";

        /// <summary>Nahkampfwaffe: 20 Schaden, 60 px weit, 90 Grad, 2 Schläge je Sekunde.</summary>
        public const string Club = "test_club";

        /// <summary>Klasse mit 100 Leben, Gun, BouncingGun und Club.</summary>
        public const string Class = "test_class";

        /// <summary>Nahkämpfer der Cyberpsychos: greift immer an.</summary>
        public const string Brawler = "test_brawler";

        /// <summary>Schütze der Cyberpsychos: greift immer an.</summary>
        public const string Shooter = "test_shooter";

        /// <summary>Unbeteiligter, der nie etwas tut; Fleisch, viel Leben.</summary>
        public const string Dummy = "test_dummy";

        private const string GunJson = @"{ ""name"": ""Testpistole"", ""description"": ""Nur für Tests."", ""kind"": ""gun"", ""tier"": 0,
  ""damageType"": ""kinetic"", ""damage"": 10, ""attacksPerSecond"": 10, ""knockbackPxPerSecond"": 100, ""noiseRadiusPx"": 300,
  ""color"": ""#ffffff"", ""icon"": ""icons/pistol"", ""handSprite"": ""weapons/pistol"", ""sound"": ""shoot_pistol"",
  ""shopPriceCredits"": 30, ""magazineSize"": 5, ""reloadSeconds"": 1, AMMO,
  ""behavior"": { ""type"": ""projectile"", ""projectilesPerShot"": 1, ""spreadDegrees"": 0, ""speedPxPerSecond"": 600,
    ""rangePx"": 480, ""radiusPx"": 4, ""bounces"": BOUNCES, ""sprite"": ""fx/bullet_small"" } }";

        private const string ClubJson = @"{ ""name"": ""Testkeule"", ""description"": ""Nur für Tests."", ""kind"": ""melee"", ""tier"": 0,
  ""damageType"": ""kinetic"", ""damage"": 20, ""attacksPerSecond"": 2, ""knockbackPxPerSecond"": 100, ""noiseRadiusPx"": 90,
  ""color"": ""#ffffff"", ""icon"": ""icons/bat"", ""handSprite"": ""weapons/bat"", ""sound"": ""melee_swing"", ""shopPriceCredits"": 20,
  ""behavior"": { ""type"": ""melee_arc"", ""reachPx"": 60, ""arcDegrees"": 90, ""sprite"": ""fx/swing_bat"" } }";

        private const string EnemyJson = @"{ ""name"": ""Testfigur"", ""characters"": [""thug""], ""health"": HEALTH,
  ""speedPxPerSecond"": 160, ""radiusPx"": 14, ""body"": ""flesh"", ""faction"": ""FACTION"", ""sightPx"": 400,
  ""creditsMin"": 0, ""creditsMax"": 0, ""canBeElite"": false, ""deathSound"": ""npc_death"", ""barks"": ""barks.gang"",
  ""brain"": BRAIN, ""attack"": ATTACK }";

        private const string BrawlerAttack = @"{ ""weapon"": ""test_club"", ""damageFactor"": 0.5, ""windupSeconds"": 0.6,
  ""pauseMinSeconds"": 1.2, ""pauseMaxSeconds"": 1.2 }";

        private const string ShooterAttack = @"{ ""weapon"": ""test_gun"", ""damageFactor"": 0.5, ""windupSeconds"": 0.8,
  ""pauseMinSeconds"": 2, ""pauseMaxSeconds"": 2.5, ""shot"": { ""projectileSpeedPxPerSecond"": 200, ""projectileRangePx"": 400,
  ""projectilesPerShot"": 1, ""spreadDegrees"": 0 } }";

        private static readonly Lazy<ContentDb> Loaded = new Lazy<ContentDb>(Load);
        private static readonly Lazy<BlockLibrary> Library = new Lazy<BlockLibrary>(() => new BlockLibrary(Db));
        private static readonly Lazy<ContentDb> Complete = new Lazy<ContentDb>(() => RealContent.Load());

        public static ContentDb Db => Loaded.Value;
        public static BlockLibrary Blocks => Library.Value;

        /// <summary>Nur die echten Inhalte, mit allen Karten.</summary>
        public static ContentDb Real => Complete.Value;

        /// <summary>Quelle mit echten und künstlichen Dateien, um für einen Test noch etwas zu ändern.</summary>
        public static MemoryContentSource CreateSource()
        {
            string classJson = RealContent.InMemory().ReadText("classes/runner.json")
                .Replace("[\"smg\"]", "[\"" + Gun + "\", \"" + BouncingGun + "\"]")
                .Replace("\"fist\"", "\"" + Club + "\"")
                .Replace("\"rollCooldown\"", "\"creditGain\"");
            return RealContent.InMemory()
                .With("weapons/" + Gun + ".json", GunJson.Replace("AMMO", "\"endlessAmmo\": true").Replace("BOUNCES", "0"))
                .With("weapons/" + BouncingGun + ".json", GunJson.Replace("AMMO", "\"maxAmmo\": 7").Replace("BOUNCES", "2"))
                .With("weapons/" + Club + ".json", ClubJson)
                .With("classes/" + Class + ".json", classJson)
                .With("enemies/" + Brawler + ".json", Enemy("psycho", 60,
                    "{ \"type\": \"brawler\", \"stance\": \"hunter\" }", BrawlerAttack))
                .With("enemies/" + Shooter + ".json", Enemy("psycho", 60,
                    "{ \"type\": \"shooter\", \"stance\": \"flanker\", \"shotsPerAttack\": 2 }", ShooterAttack))
                .With("enemies/" + Dummy + ".json", Enemy("civil", 1000,
                    "{ \"type\": \"brawler\", \"stance\": \"hunter\" }", BrawlerAttack));
        }

        private static string Enemy(string faction, int health, string brain, string attack)
        {
            return EnemyJson.Replace("FACTION", faction).Replace("HEALTH", health.ToString()).Replace("BRAIN", brain)
                .Replace("ATTACK", attack);
        }

        private static ContentDb Load()
        {
            ContentLoadResult result = ContentLoader.Load(CreateSource());
            Assert.That(result.Problems.Format(), Is.Empty);
            return result.Db;
        }
    }
}
