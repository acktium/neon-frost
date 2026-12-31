using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Schadensmatrix, Deckel, Status, Explosionen und Rückstoß. Datei: tuning/combat.json.</summary>
    public sealed class CombatTuning
    {
        internal CombatTuning(FieldReader r)
        {
            MaxDamageFactor = r.Float("maxDamageFactor", 1f, 5f, "höchster Faktor aller Angriffsboni zusammen");
            MaxDamageReduction = r.Float("maxDamageReduction", 0f, 0.9f,
                "höchste Schadensminderung aller Panzerungen zusammen, als Anteil");
            BrotherDamageFactor = r.Float("brotherDamageFactor", 0f, 1f, "Schadensfaktor, wenn ein Bruder den anderen trifft");
            PlayerExplosionDamageFactor = r.Float("playerExplosionDamageFactor", 0f, 1f,
                "Schadensfaktor jeder Explosion an einem Bruder");
            UnawareDamageFactor = r.Float("unawareDamageFactor", 1f, 5f, "Überraschungsfaktor gegen Ahnungslose");
            SleepingDamageFactor = r.Float("sleepingDamageFactor", 1f, 5f, "Überraschungsfaktor gegen Schlafende");
            FrozenMeleeDamageFactor = r.Float("frozenMeleeDamageFactor", 1f, 5f, "Überraschungsfaktor im Nahkampf gegen Eingefrorene");
            DamageByBody = new DamageMatrix(r.Object("damageByBody",
                "Schadensfaktor je Schadensart gegen Fleisch, Panzerung und Roboter [flesh, armor, robot]"));
            BurnTickDamage = r.Float("burnTickDamage", 0f, 50f, "Schaden je Brandtakt");
            BurnTickSeconds = r.Float("burnTickSeconds", 0.05f, 2f, "Abstand der Brandtakte");
            BurnSeconds = r.Float("burnSeconds", 0f, 20f, "Branddauer nach einem Feuertreffer");
            PlayerBurnSeconds = r.Float("playerBurnSeconds", 0f, 20f, "Branddauer eines Bruders nach einem Feuertreffer");
            FireZoneTickDamage = r.Float("fireZoneTickDamage", 0f, 50f, "Schaden je Takt im Feuerteppich");
            FireZoneTickSeconds = r.Float("fireZoneTickSeconds", 0.05f, 2f, "Abstand der Takte im Feuerteppich");
            FireZoneBurnSeconds = r.Float("fireZoneBurnSeconds", 0f, 20f, "Branddauer nach dem Verlassen des Feuerteppichs");
            ChillSpeedFactor = r.Float("chillSpeedFactor", 0.1f, 1f, "Tempofaktor unterkühlter Gegner");
            ShockStunRobotSeconds = r.Float("shockStunRobotSeconds", 0f, 5f, "Betäubung von Robotern durch Schock");
            ShockStunPersonSeconds = r.Float("shockStunPersonSeconds", 0f, 5f, "Betäubung von Menschen durch Schock");
            BossStunFactor = r.Float("bossStunFactor", 0f, 1f, "Faktor auf Betäubung bei Bossen");
            BossStunMaxSeconds = r.Float("bossStunMaxSeconds", 0f, 5f, "längste Betäubung eines Bosses");
            BossStunCooldownSeconds = r.Float("bossStunCooldownSeconds", 0f, 60f, "Schutz eines Bosses vor der nächsten Betäubung");
            ExplosionNoiseRadiusPx = r.Float("explosionNoiseRadiusPx", 0f, 3000f, "Hörweite einer Explosion");
            ExplosionEdgeDamageFactor = r.Float("explosionEdgeDamageFactor", 0f, 1f, "Schadensfaktor am Rand einer Explosion");
            ExplosionKnockbackPxPerSecond = r.Float("explosionKnockbackPxPerSecond", 0f, 2000f, "Rückstoß einer Explosion");
            ExplosionTileDamage = r.Float("explosionTileDamage", 0f, 500f, "fester Schaden einer Explosion an Kacheln");
            ExplosionTileCenterDamage = r.Float("explosionTileCenterDamage", 0f, 500f,
                "zusätzlicher Schaden an Kacheln in der Mitte der Explosion");
            ExplosionPropDamageFactor = r.Float("explosionPropDamageFactor", 0f, 5f, "Schadensfaktor einer Explosion an Props");
            BarrelFuseMinSeconds = r.Float("barrelFuseMinSeconds", 0f, 2f, "kürzeste Verzögerung einer Kettenreaktion");
            BarrelFuseMaxSeconds = r.Float("barrelFuseMaxSeconds", 0f, 2f, "längste Verzögerung einer Kettenreaktion");
            KnockbackMaxPxPerSecond = r.Float("knockbackMaxPxPerSecond", 100f, 2000f, "höchstes Tempo durch Rückstoß");
            KnockbackDecayPerSecond = r.Float("knockbackDecayPerSecond", 1f, 40f, "Abklingen des Rückstoßes je Sekunde");
            KnockbackStopPxPerSecond = r.Float("knockbackStopPxPerSecond", 0f, 100f, "darunter endet der Rückstoß");
            WallHitPxPerSecond = r.Float("wallHitPxPerSecond", 50f, 2000f, "ab diesem Rückstoß ist ein Aufprall an der Wand zu hören");
            KnockbackPersonFactor = r.Float("knockbackPersonFactor", 0f, 5f, "Rückstoßfaktor bei Menschen");
            KnockbackArmorFactor = r.Float("knockbackArmorFactor", 0f, 5f, "Rückstoßfaktor bei Gepanzerten");
            KnockbackRobotFactor = r.Float("knockbackRobotFactor", 0f, 5f, "Rückstoßfaktor bei Robotern");
            PlayerKnockbackFactor = r.Float("playerKnockbackFactor", 0f, 5f, "Rückstoßfaktor bei den Brüdern");
            BulletTileDamage = r.Float("bulletTileDamage", 0f, 100f, "Schaden kinetischer Kugeln an Kacheln");
            OtherTileDamage = r.Float("otherTileDamage", 0f, 100f, "Schaden anderer Geschosse an Kacheln");
            MeleeTileDamageFactor = r.Float("meleeTileDamageFactor", 0f, 5f,
                "Anteil des Waffenschadens, der im Nahkampf an Kacheln ankommt");
            DeflectedSpeedFactor = r.Float("deflectedSpeedFactor", 0.5f, 3f, "Tempofaktor zurückgeworfener Kugeln");
            DeflectedSeconds = r.Float("deflectedSeconds", 0.1f, 5f, "Flugzeit zurückgeworfener Kugeln");
            MaxProjectiles = r.Int("maxProjectiles", 50, 2000, "höchstens gleichzeitig fliegende Geschosse");
            BrotherBulletMinDamage = r.Float("brotherBulletMinDamage", 0f, 100f,
                "schwächere Kugeln eines Bruders fliegen durch den anderen hindurch");
            RapidAttacksPerSecond = r.Float("rapidAttacksPerSecond", 1f, 40f,
                "ab dieser Rate gilt eine Waffe als Dauerfeuer: kein Trefferstopp, leiseres Echo, kleinerer Rückstoß im Bild");
            GrenadeDragPerSecond = r.Float("grenadeDragPerSecond", 0f, 20f,
                "Abbremsen geworfener Granaten je Sekunde");
            GrenadeContactSeconds = r.Float("grenadeContactSeconds", 0f, 2f,
                "erst so kurz vor der Zündung bleibt eine Granate an Figuren hängen");
            FlameFullRangeFraction = r.Float("flameFullRangeFraction", 0f, 1f,
                "Anteil der Flammenreichweite, auf dem Flammen noch voll wirken");
            FlamePropDamageFactor = r.Float("flamePropDamageFactor", 0f, 10f,
                "Schadensfaktor von Flammen an brennbaren Props");
            MeleeLockedDoorDamageFactor = r.Float("meleeLockedDoorDamageFactor", 0f, 5f,
                "Anteil des Waffenschadens, der im Nahkampf ohne Werkzeug an verriegelten Türen ankommt");
            MeleeLockedDoorMinDamage = r.Float("meleeLockedDoorMinDamage", 0f, 100f,
                "Mindestschaden dabei");
            DoorBashNoiseRadiusPx = r.Float("doorBashNoiseRadiusPx", 0f, 2000f,
                "Hörweite eines Schlags gegen eine Tür");
            LockedDoorBashNoiseRadiusPx = r.Float("lockedDoorBashNoiseRadiusPx", 0f, 2000f,
                "Hörweite eines Schlags ohne Werkzeug gegen eine verriegelte Tür");
            DeflectedUnawareDamageFactor = r.Float("deflectedUnawareDamageFactor", 1f, 5f,
                "Überraschungsfaktor zurückgeworfener Kugeln gegen Ahnungslose");
            PropsHitByEnemies = r.KeyList("propsHitByEnemies", ContentKinds.Props, 1, 40,
                "Props, die Kugeln der Gegner beschädigen; alle anderen halten stand");
            FlammableProps = r.KeyList("flammableProps", ContentKinds.Props, 1, 40,
                "Props, die Flammen beschädigen; alle anderen halten stand");
            SustainedDamageByTier = r.FloatRows("sustainedDamageByTier", 2, 0f, 500f, 4, 4,
                "erlaubter Schaden je Sekunde samt Nachladen je Waffenstufe ab 0, als [kleinster, größter]");
            KnockbackReferenceDamage = r.Float("knockbackReferenceDamage", 1f, 500f,
                "bei diesem Schaden wirkt der Rückstoß einer Waffe genau einfach");
            KnockbackMinFactor = r.Float("knockbackMinFactor", 0f, 1f, "kleinster Rückstoßfaktor schwacher Treffer");
            KnockbackMaxFactor = r.Float("knockbackMaxFactor", 1f, 5f, "größter Rückstoßfaktor starker Treffer");
            KnockbackMeleeFactor = r.Float("knockbackMeleeFactor", 0f, 5f, "Rückstoßfaktor im Nahkampf");
            FlinchSeconds = r.Float("flinchSeconds", 0f, 1f, "Zucken eines getroffenen Gegners, Grunddauer");
            FlinchPerHealthFraction = r.Float("flinchPerHealthFraction", 0f, 3f,
                "zusätzliches Zucken in Sekunden, wenn der Treffer das ganze Leben kostete; sonst anteilig");
            FlinchMeleeSeconds = r.Float("flinchMeleeSeconds", 0f, 1f, "zusätzliches Zucken im Nahkampf");
            FlinchArmorFactor = r.Float("flinchArmorFactor", 0f, 2f, "Zeitfaktor auf das Zucken bei Gepanzerten");
            FlinchRobotFactor = r.Float("flinchRobotFactor", 0f, 2f, "Zeitfaktor auf das Zucken bei Robotern");
            FlinchPsychoFactor = r.Float("flinchPsychoFactor", 0f, 2f, "Zeitfaktor auf das Zucken bei Cyberpsychos");
            FlinchKnockbackSeconds = r.Float("flinchKnockbackSeconds", 0f, 1f, "zusätzliches Zucken bei vollem Rückstoß; sonst anteilig");
            FlinchFullKnockbackPxPerSecond = r.Float("flinchFullKnockbackPxPerSecond", 1f, 2000f,
                "ab diesem Rückstoß der Waffe gilt der volle Zuschlag");
            ExplosionPropReachPx = r.Float("explosionPropReachPx", 0f, 100f, "so weit über den Radius hinaus trifft eine Explosion Props");
            ExplosionPropFalloffPx = r.Float("explosionPropFalloffPx", 0f, 200f,
                "so weit über dem Radius sinkt der Schaden an Props auf null");
            ExplosionTileReachPx = r.Float("explosionTileReachPx", 0f, 100f,
                "so weit über den Radius hinaus trifft eine Explosion Wände und Türen");
            BodyHitExtraWidthPx = r.Float("bodyHitExtraWidthPx", 0f, 40f,
                "so viel breiter als ihr Radius ist eine Figur für Geschosse, je Seite");
            BodyHitExtraHeightPx = r.Float("bodyHitExtraHeightPx", 0f, 40f,
                "so viel höher als ihr Radius ist eine Figur für Geschosse, nach oben und unten");
            FireBodyFactor = r.Float("fireBodyFactor", 0f, 2f, "Anteil des Körpers, der im Feuer zählt; wer es nur streift, brennt nicht");
            ConeSpeedMinFactor = r.Float("coneSpeedMinFactor", 0.1f, 2f, "langsamste Kugel eines Schrotschusses");
            ConeSpeedMaxFactor = r.Float("coneSpeedMaxFactor", 0.1f, 2f, "schnellste Kugel eines Schrotschusses");
        }

        public float FireBodyFactor { get; }
        public float ConeSpeedMinFactor { get; }
        public float ConeSpeedMaxFactor { get; }
        public float MaxDamageFactor { get; }
        public float MaxDamageReduction { get; }
        public float BrotherDamageFactor { get; }
        public float PlayerExplosionDamageFactor { get; }
        public float UnawareDamageFactor { get; }
        public float SleepingDamageFactor { get; }
        public float FrozenMeleeDamageFactor { get; }
        public DamageMatrix DamageByBody { get; }
        public float BurnTickDamage { get; }
        public float BurnTickSeconds { get; }
        public float BurnSeconds { get; }
        public float PlayerBurnSeconds { get; }
        public float FireZoneTickDamage { get; }
        public float FireZoneTickSeconds { get; }
        public float FireZoneBurnSeconds { get; }
        public float ChillSpeedFactor { get; }
        public float ShockStunRobotSeconds { get; }
        public float ShockStunPersonSeconds { get; }
        public float BossStunFactor { get; }
        public float BossStunMaxSeconds { get; }
        public float BossStunCooldownSeconds { get; }
        public float ExplosionNoiseRadiusPx { get; }
        public float ExplosionEdgeDamageFactor { get; }
        public float ExplosionKnockbackPxPerSecond { get; }
        public float ExplosionTileDamage { get; }
        public float ExplosionTileCenterDamage { get; }
        public float ExplosionPropDamageFactor { get; }
        public float BarrelFuseMinSeconds { get; }
        public float BarrelFuseMaxSeconds { get; }
        public float KnockbackMaxPxPerSecond { get; }
        public float KnockbackDecayPerSecond { get; }
        public float KnockbackStopPxPerSecond { get; }
        public float WallHitPxPerSecond { get; }
        public float KnockbackPersonFactor { get; }
        public float KnockbackArmorFactor { get; }
        public float KnockbackRobotFactor { get; }
        public float PlayerKnockbackFactor { get; }
        public float BulletTileDamage { get; }
        public float OtherTileDamage { get; }
        public float MeleeTileDamageFactor { get; }
        public float DeflectedSpeedFactor { get; }
        public float DeflectedSeconds { get; }
        public int MaxProjectiles { get; }
        public float BrotherBulletMinDamage { get; }
        public float RapidAttacksPerSecond { get; }
        public float GrenadeDragPerSecond { get; }
        public float GrenadeContactSeconds { get; }
        public float FlameFullRangeFraction { get; }
        public float FlamePropDamageFactor { get; }
        public float MeleeLockedDoorDamageFactor { get; }
        public float MeleeLockedDoorMinDamage { get; }
        public float DoorBashNoiseRadiusPx { get; }
        public float LockedDoorBashNoiseRadiusPx { get; }
        public float DeflectedUnawareDamageFactor { get; }
        public IReadOnlyList<string> PropsHitByEnemies { get; }
        public IReadOnlyList<string> FlammableProps { get; }

        /// <summary>Je Waffenstufe ab 0 das Band [kleinster, größter] für WeaponDef.SustainedDamagePerSecond.</summary>
        public IReadOnlyList<IReadOnlyList<float>> SustainedDamageByTier { get; }
        public float KnockbackReferenceDamage { get; }
        public float KnockbackMinFactor { get; }
        public float KnockbackMaxFactor { get; }
        public float KnockbackMeleeFactor { get; }
        public float FlinchSeconds { get; }
        public float FlinchPerHealthFraction { get; }
        public float FlinchMeleeSeconds { get; }
        public float FlinchArmorFactor { get; }
        public float FlinchRobotFactor { get; }
        public float FlinchPsychoFactor { get; }
        public float FlinchKnockbackSeconds { get; }
        public float FlinchFullKnockbackPxPerSecond { get; }
        public float ExplosionPropReachPx { get; }
        public float ExplosionPropFalloffPx { get; }
        public float ExplosionTileReachPx { get; }
        public float BodyHitExtraWidthPx { get; }
        public float BodyHitExtraHeightPx { get; }
    }
}
