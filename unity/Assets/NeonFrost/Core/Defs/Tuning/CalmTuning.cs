using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält die Ruhegrenzen (W-10): Alles, was die Brüder angreift, wird beim Laden dagegen geprüft.
    /// Datei: tuning/calm.json.
    /// </summary>
    public sealed class CalmTuning
    {
        internal CalmTuning(FieldReader r)
        {
            MaxProjectileSpeedPxPerSecond = r.Float("maxProjectileSpeedPxPerSecond", 50f, 1000f,
                "höchstes Tempo gegnerischer Kugeln, Bosse und Geschütze eingeschlossen");
            MaxProjectileRangePx = r.Float("maxProjectileRangePx", 50f, 2000f,
                "größte Flugweite gegnerischer Kugeln, Bosse und Geschütze eingeschlossen");
            MaxProjectilesPerShot = r.Int("maxProjectilesPerShot", 1, 12, "höchstens so viele Kugeln je Schuss eines Gegners");
            MinRangedWindupSeconds = r.Float("minRangedWindupSeconds", 0.1f, 3f, "kürzeste Ansage eines Schützen");
            EliteRangedWindupSeconds = r.Float("eliteRangedWindupSeconds", 0.1f, 3f,
                "kürzeste Ansage eines Schützen mit Elite-Implantat");
            MinMeleeWindupSeconds = r.Float("minMeleeWindupSeconds", 0.1f, 3f, "kürzeste Ansage eines Nahkämpfers");
            MinSpecialWindupSeconds = r.Float("minSpecialWindupSeconds", 0.1f, 3f,
                "kürzeste Ansage eines Spezialangriffs von Cyberpsychos");
            MinTurretWindupSeconds = r.Float("minTurretWindupSeconds", 0.1f, 3f, "kürzestes sichtbares Anvisieren eines Geschützes");
            MinBossAnnounceSeconds = r.Float("minBossAnnounceSeconds", 0.1f, 5f,
                "kürzeste Zeit von der ersten Ansage eines Bossangriffs bis zum ersten möglichen Treffer");
            MinBossRecoverySeconds = r.Float("minBossRecoverySeconds", 0f, 10f, "kürzeste Erholung eines Bosses nach jedem Angriff");
            MinAttackPauseSeconds = r.Float("minAttackPauseSeconds", 0.1f, 10f, "kürzeste Pause eines Gegners zwischen zwei Angriffen");
            MaxSpeedPxPerSecond = r.Float("maxSpeedPxPerSecond", 50f, 400f, "höchstes Grundtempo eines Gegners oder Bosses");
            ShootersPerBrotherByFloor = r.IntList("shootersPerBrotherByFloor", 1, 6, 1, 99,
                "so viele Schützen dürfen einen Bruder zugleich angreifen, je Ebene");
            ShootersTotalByFloor = r.IntList("shootersTotalByFloor", 1, 8, 1, 99,
                "so viele Schützen dürfen insgesamt zugleich angreifen, je Ebene");
            BrawlersPerBrotherByFloor = r.IntList("brawlersPerBrotherByFloor", 1, 6, 1, 99,
                "so viele Nahkämpfer dürfen einen Bruder zugleich bedrängen, je Ebene");
            MaxFighters = r.Int("maxFighters", 1, 40,
                "so viele Gegner kämpfen zugleich gegen die Brüder; die übrigen halten Abstand und rücken nach");
            RightPauseSeconds = r.Float("rightPauseSeconds", 0f, 10f,
                "Atempause, bevor ein frei gewordenes Angriffsrecht wieder vergeben wird");
            BrawlerTimeoutSeconds = r.Float("brawlerTimeoutSeconds", 0.5f, 20f,
                "ein Nahkämpfer ohne Nähe verliert sein Recht nach dieser Zeit");
            MaxBossHelpers = r.Int("maxBossHelpers", 1, 10, "höchstens so viele lebende Helfer eines Bosses");
            MinBossThresholdGap = r.Float("minBossThresholdGap", 0f, 0.5f,
                "kleinster Abstand zweier Boss-Schwellen (Phase oder Helfer) als Lebensanteil");
        }

        public float MaxProjectileSpeedPxPerSecond { get; }
        public float MaxProjectileRangePx { get; }
        public int MaxProjectilesPerShot { get; }
        public float MinRangedWindupSeconds { get; }
        public float EliteRangedWindupSeconds { get; }
        public float MinMeleeWindupSeconds { get; }
        public float MinSpecialWindupSeconds { get; }
        public float MinTurretWindupSeconds { get; }
        public float MinBossAnnounceSeconds { get; }
        public float MinBossRecoverySeconds { get; }
        public float MinAttackPauseSeconds { get; }
        public float MaxSpeedPxPerSecond { get; }
        public IReadOnlyList<int> ShootersPerBrotherByFloor { get; }
        public IReadOnlyList<int> ShootersTotalByFloor { get; }
        public IReadOnlyList<int> BrawlersPerBrotherByFloor { get; }
        public int MaxFighters { get; }
        public float RightPauseSeconds { get; }
        public float BrawlerTimeoutSeconds { get; }
        public int MaxBossHelpers { get; }
        public float MinBossThresholdGap { get; }
    }
}
