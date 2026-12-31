using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Kampfverhalten, Bewegung und Zuschläge je Ebene für alle Gegner. Datei: tuning/enemies.json.</summary>
    public sealed class EnemyTuning
    {
        internal EnemyTuning(FieldReader r)
        {
            HealthBase = r.Float("healthBase", 0.1f, 10f, "Lebensfaktor auf Ebene 1");
            HealthPerFloor = r.Float("healthPerFloor", 0f, 2f, "zusätzlicher Lebensfaktor je weiterer Ebene");
            DamageBase = r.Float("damageBase", 0.1f, 10f, "Schadensfaktor auf Ebene 1");
            DamagePerFloor = r.Float("damagePerFloor", 0f, 2f, "zusätzlicher Schadensfaktor je weiterer Ebene");
            SoloHealthFactor = r.Float("soloHealthFactor", 0.1f, 2f, "Lebensfaktor, wenn nur ein Bruder spielt");
            HealthPerMod = r.Float("healthPerMod", 0f, 1f, "zusätzlicher Lebensfaktor je Implantat eines Bruders im Schnitt");
            DamagePerMod = r.Float("damagePerMod", 0f, 1f, "zusätzlicher Schadensfaktor je Implantat eines Bruders im Schnitt");
            MaxCountedMods = r.Int("maxCountedMods", 0, 100, "höchstens so viele Implantate zählen");
            BossHealthPerFloor = r.Float("bossHealthPerFloor", 0f, 2f, "zusätzlicher Lebensfaktor eines Bosses je weiterer Ebene");
            BossHealthPerMod = r.Float("bossHealthPerMod", 0f, 1f,
                "zusätzlicher Lebensfaktor eines Bosses je Implantat eines Bruders im Schnitt");
            BossDamageFactor = r.Float("bossDamageFactor", 0.1f, 5f, "Schadensfaktor aller Bosse");
            BossDamagePerMod = r.Float("bossDamagePerMod", 0f, 1f,
                "zusätzlicher Schadensfaktor eines Bosses je Implantat eines Bruders im Schnitt");
            ArmorPlatesHealthFactor = r.Float("armorPlatesHealthFactor", 1f, 5f, "Lebensfaktor durch Platten");
            EliteLateFloor = r.Int("eliteLateFloor", 1, 20,
                "ab dieser Ebene werden mehr Gegner Elite, je mehr Implantate die Brüder haben");
            EliteChancePerMod = r.Float("eliteChancePerMod", 0f, 1f, "Anteil je Implantat eines Bruders im Schnitt");
            BrawlerSpeedFactor = r.Float("brawlerSpeedFactor", 0.1f, 2f, "Tempofaktor von Nahkämpfern auf ihr Grundtempo");
            ShooterSpeedFactor = r.Float("shooterSpeedFactor", 0.1f, 2f, "Tempofaktor von Schützen auf ihr Grundtempo");
            CloseDistancePx = r.Float("closeDistancePx", 50f, 800f, "Wunschabstand der Stellung close");
            FlankerDistancePx = r.Float("flankerDistancePx", 50f, 800f, "Wunschabstand der Stellung flanker");
            AnchorDistancePx = r.Float("anchorDistancePx", 50f, 800f, "Wunschabstand der Stellung anchor");
            ApproachDistanceFactor = r.Float("approachDistanceFactor", 1f, 3f,
                "rückt nach, wenn der Abstand den Wunschabstand um diesen Faktor übersteigt");
            RetreatDistanceFactor = r.Float("retreatDistanceFactor", 0f, 1f,
                "weicht zurück, wenn der Abstand unter diesen Anteil des Wunschabstands fällt");
            RetreatSpeedFactor = r.Float("retreatSpeedFactor", 0f, 1f, "Tempofaktor beim Zurückweichen");
            FlankerStrafeFactor = r.Float("flankerStrafeFactor", 0f, 1f, "seitlicher Tempofaktor der Stellung flanker");
            AnchorStrafeFactor = r.Float("anchorStrafeFactor", 0f, 1f, "seitlicher Tempofaktor der Stellung anchor");
            FlankOffsetPx = r.Float("flankOffsetPx", 0f, 500f, "seitlicher Versatz beim Heranlaufen von der Flanke");
            WaitRingOuterPx = r.Float("waitRingOuterPx", 50f, 800f, "Nahkämpfer ohne Angriffsrecht warten innerhalb dieses Abstands");
            WaitRingInnerPx = r.Float("waitRingInnerPx", 20f, 800f, "und außerhalb dieses Abstands");
            MeleeReachFactor = r.Float("meleeReachFactor", 0.1f, 1f,
                "sagt den Schlag an, sobald das Ziel in diesem Anteil der Reichweite ist");
            AimLockSeconds = r.Float("aimLockSeconds", 0f, 2f, "so lange vor dem Angriff steht die Richtung fest");
            ReactionMinSeconds = r.Float("reactionMinSeconds", 0f, 5f, "kürzeste Zeit vom Erkennen bis zum ersten Angriff");
            ReactionMaxSeconds = r.Float("reactionMaxSeconds", 0f, 5f, "längste Zeit vom Erkennen bis zum ersten Angriff");
            ChaseWithoutSightSeconds = r.Float("chaseWithoutSightSeconds", 0f, 60f,
                "so lange läuft ein Gegner zum letzten bekannten Ort weiter");
            CombatSmoothingPerSecond = r.Float("combatSmoothingPerSecond", 1f, 60f, "Annäherung an das Wunschtempo je Sekunde im Kampf");
            CalmSmoothingPerSecond = r.Float("calmSmoothingPerSecond", 1f, 60f, "Annäherung an das Wunschtempo je Sekunde in Ruhe");
            WanderSpeedFactor = r.Float("wanderSpeedFactor", 0f, 1f, "Tempofaktor beim Schlendern");
            CollisionRadiusFactor = r.Float("collisionRadiusFactor", 0.3f, 1f, "Körperradius an Wänden als Anteil des Trefferradius");
            ActiveHalfWidthPx = r.Float("activeHalfWidthPx", 300f, 3000f,
                "Gegner denken nur in diesem Abstand links und rechts eines Bruders");
            ActiveHalfHeightPx = r.Float("activeHalfHeightPx", 300f, 3000f,
                "Gegner denken nur in diesem Abstand über und unter einem Bruder");
            BodyDistancePx = r.Float("bodyDistancePx", 0f, 60f, "Mindestabstand zweier Figuren");
            BarkMaxCount = r.Int("barkMaxCount", 0, 20, "höchstens so viele Sprüche");
            BarkWindowSeconds = r.Float("barkWindowSeconds", 0f, 20f, "innerhalb dieser Zeit");
            AllyDamageFactor = r.Float("allyDamageFactor", 0f, 5f, "Schadensfaktor verbündeter Figuren");
            AllyStunSeconds = r.Float("allyStunSeconds", 0f, 5f, "so lange betäuben Nahkampftreffer verbündeter Figuren");
            AllyHurryFactor = r.Float("allyHurryFactor", 1f, 3f, "Tempofaktor verbündeter Figuren, die zurückgefallen sind");
            FleeSpeedFactor = r.Float("fleeSpeedFactor", 0.5f, 3f, "Tempofaktor auf der Flucht");
            StrafeMinSeconds = r.Float("strafeMinSeconds", 0.2f, 30f, "früheste Zeit, nach der ein Gegner die Seite wechselt");
            StrafeMaxSeconds = r.Float("strafeMaxSeconds", 0.2f, 30f, "späteste Zeit, nach der ein Gegner die Seite wechselt");
            SummonMinPx = r.Float("summonMinPx", 0f, 1000f, "Helfer eines Bosses erscheinen mindestens so weit von ihm");
            SummonMaxPx = r.Float("summonMaxPx", 50f, 2000f, "und höchstens so weit");
            SummonBrotherMinPx = r.Float("summonBrotherMinPx", 0f, 1000f, "Abstand der Helfer zu den Brüdern");
            SummonBrotherCloseMinPx = r.Float("summonBrotherCloseMinPx", 0f, 1000f,
                "Abstand zu den Brüdern, wenn weiter weg kein Platz ist");
            TargetHealthFactor = r.Float("targetHealthFactor", 0.5f, 10f, "Lebensfaktor einer Zielperson");
            EliteLateAffixes = r.KeyList("eliteLateAffixes", ContentKinds.Affixes, 1, 20, "eines davon bekommen diese Gegner");
            ChatterRangePx = r.Float("chatterRangePx", 0f, 1000f, "Leute sprechen von selbst, wenn ein Bruder so nah ist");
            ChatterChance = r.Float("chatterChance", 0f, 1f, "Wahrscheinlichkeit, dass sie es dann tun");
            ChatterFirstMaxSeconds = r.Float("chatterFirstMaxSeconds", 0f, 120f, "spätester erster Gedanke einer Figur");
            ChatterMinSeconds = r.Float("chatterMinSeconds", 1f, 300f, "früheste Zeit bis zum nächsten Gedanken");
            ChatterMaxSeconds = r.Float("chatterMaxSeconds", 1f, 300f, "späteste Zeit bis zum nächsten Gedanken");
            WatchRangePx = r.Float("watchRangePx", 0f, 2000f, "so nah an einem Vorfall reden Leute über ihn");
            SoloStreet = new SoloStreetTuning(r.Object("soloStreet", "Straßenfeinde, wenn nur ein Bruder spielt"));
        }

        public float HealthBase { get; }
        public float HealthPerFloor { get; }
        public float DamageBase { get; }
        public float DamagePerFloor { get; }
        public float SoloHealthFactor { get; }
        public float HealthPerMod { get; }
        public float DamagePerMod { get; }
        public int MaxCountedMods { get; }
        public float BossHealthPerFloor { get; }
        public float BossHealthPerMod { get; }
        public float BossDamageFactor { get; }
        public float BossDamagePerMod { get; }
        public float ArmorPlatesHealthFactor { get; }
        public int EliteLateFloor { get; }
        public float EliteChancePerMod { get; }
        public float BrawlerSpeedFactor { get; }
        public float ShooterSpeedFactor { get; }
        public float CloseDistancePx { get; }
        public float FlankerDistancePx { get; }
        public float AnchorDistancePx { get; }
        public float ApproachDistanceFactor { get; }
        public float RetreatDistanceFactor { get; }
        public float RetreatSpeedFactor { get; }
        public float FlankerStrafeFactor { get; }
        public float AnchorStrafeFactor { get; }
        public float FlankOffsetPx { get; }
        public float WaitRingOuterPx { get; }
        public float WaitRingInnerPx { get; }
        public float MeleeReachFactor { get; }
        public float AimLockSeconds { get; }
        public float ReactionMinSeconds { get; }
        public float ReactionMaxSeconds { get; }
        public float ChaseWithoutSightSeconds { get; }
        public float CombatSmoothingPerSecond { get; }
        public float CalmSmoothingPerSecond { get; }
        public float WanderSpeedFactor { get; }
        public float CollisionRadiusFactor { get; }
        public float ActiveHalfWidthPx { get; }
        public float ActiveHalfHeightPx { get; }
        public float BodyDistancePx { get; }
        public int BarkMaxCount { get; }
        public float BarkWindowSeconds { get; }
        public float AllyDamageFactor { get; }
        public float AllyStunSeconds { get; }
        public float AllyHurryFactor { get; }
        public float FleeSpeedFactor { get; }
        public float StrafeMinSeconds { get; }
        public float StrafeMaxSeconds { get; }
        public float SummonMinPx { get; }
        public float SummonMaxPx { get; }
        public float SummonBrotherMinPx { get; }
        public float SummonBrotherCloseMinPx { get; }
        public float TargetHealthFactor { get; }
        public IReadOnlyList<string> EliteLateAffixes { get; }
        public float ChatterRangePx { get; }
        public float ChatterChance { get; }
        public float ChatterFirstMaxSeconds { get; }
        public float ChatterMinSeconds { get; }
        public float ChatterMaxSeconds { get; }
        public float WatchRangePx { get; }
        public SoloStreetTuning SoloStreet { get; }
    }
}
