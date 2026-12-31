using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Trefferstopp, Wackeln, Zahlen und Taumeln. Datei: tuning/feedback.json.</summary>
    public sealed class FeedbackTuning
    {
        internal FeedbackTuning(FieldReader r)
        {
            HitStopTimeFactor = r.Float("hitStopTimeFactor", 0f, 1f, "Tempo der Welt während eines Trefferstopps; 0 hält sie ganz an");
            HitStopMaxSeconds = r.Float("hitStopMaxSeconds", 0f, 0.5f, "längster Trefferstopp");
            HitStopGapSeconds = r.Float("hitStopGapSeconds", 0f, 5f, "Mindestabstand zweier Trefferstopps");
            HitStopCritSeconds = r.Float("hitStopCritSeconds", 0f, 0.5f, "Trefferstopp bei einem kritischen Treffer");
            HitStopMeleeSeconds = r.Float("hitStopMeleeSeconds", 0f, 0.5f, "Trefferstopp bei einem Nahkampftreffer");
            HitStopStrongMeleeSeconds = r.Float("hitStopStrongMeleeSeconds", 0f, 0.5f, "Trefferstopp bei einem starken Nahkampftreffer");
            StrongMeleeDamage = r.Float("strongMeleeDamage", 0f, 500f, "ab diesem Schaden gilt ein Nahkampftreffer als stark");
            HitStopKillSeconds = r.Float("hitStopKillSeconds", 0f, 0.5f, "Trefferstopp bei einer Tötung");
            HitStopHeavyKillSeconds = r.Float("hitStopHeavyKillSeconds", 0f, 0.5f, "Trefferstopp bei der Tötung eines Schweren");
            ShakeMaxPx = r.Float("shakeMaxPx", 0f, 40f, "stärkstes Wackeln");
            ShakeFactor = r.Float("shakeFactor", 0f, 5f, "Faktor von Stärke auf Pixel");
            ShakeDecayPerSecond = r.Float("shakeDecayPerSecond", 0f, 100f, "Abklingen des Wackelns je Sekunde");
            KickMaxPx = r.Float("kickMaxPx", 0f, 40f, "stärkster Kamerastoß in eine Richtung");
            KickDecayPerSecond = r.Float("kickDecayPerSecond", 0f, 100f, "Abklingen des Kamerastoßes je Sekunde");
            FlashDecayPerSecond = r.Float("flashDecayPerSecond", 0f, 100f, "Abklingen eines Bildschirmblitzes je Sekunde");
            NumberMergeSeconds = r.Float("numberMergeSeconds", 0f, 5f, "Treffer in dieser Zeit ergeben eine Zahl");
            NumberGrowMaxSeconds = r.Float("numberGrowMaxSeconds", 0f, 10f, "so lange wächst eine Zahl höchstens, dann beginnt eine neue");
            NumberStrongFactor = r.Float("numberStrongFactor", 1f, 5f,
                "über diesem Wirkfaktor (Körper, Überraschung, Boss-Schutz) steht die Zahl als wirksam da");
            NumberWeakFactor = r.Float("numberWeakFactor", 0f, 1f, "unter diesem Wirkfaktor steht die Zahl als schwach da");
            NumberSeconds = r.Float("numberSeconds", 0.1f, 5f, "Anzeigedauer eines schwebenden Textes");
            NumberRisePxPerSecond = r.Float("numberRisePxPerSecond", 0f, 200f, "Aufstieg eines schwebenden Textes");
            NumberSmallMax = r.Int("numberSmallMax", 1, 12, "so viele gewöhnliche Schadenszahlen stehen höchstens zugleich im Bild");
            NumberLargeMax = r.Int("numberLargeMax", 1, 14, "so viele starke und kritische dazu");
            SignSearchersMax = r.Int("signSearchersMax", 0, 20, "bei so vielen Suchenden läuft die Uhr über dem Kopf, den nächsten zuerst");
            SignSuspiciousMax = r.Int("signSuspiciousMax", 1, 20,
                "über so vielen Arglosen steht das Zeichen für Verdacht, der stärkste zuerst");
            SignNamesMax = r.Int("signNamesMax", 1, 20, "über so vielen Gegnern stehen höchstens Namen, den nächsten zuerst");
            SignNamesLateMax = r.Int("signNamesLateMax", 1, 20, "dasselbe auf späten Ebenen");
            SignNamesLateFloor = r.Int("signNamesLateFloor", 1, 20, "ab dieser Ebene gilt signNamesLateMax");
            NumberStackMax = r.Int("numberStackMax", 1, 10, "höchstens gestapelte Texte");
            FlinchGapSeconds = r.Float("flinchGapSeconds", 0f, 5f, "Mindestabstand, in dem ein Gegner taumelt");
            FlinchMaxSeconds = r.Float("flinchMaxSeconds", 0f, 2f,
                "längster Anteil des Taumelns durch verlorenes Leben; Schlag und Rückstoß kommen dazu");
            CorpseThrowMaxPx = r.Float("corpseThrowMaxPx", 0f, 300f, "so weit fliegt ein Besiegter höchstens");
            RumbleHeavyShot = r.Float("rumbleHeavyShot", 0f, 1f, "Vibration beim Schuss einer schweren Waffe");
            RumbleHeavyShotSeconds = r.Float("rumbleHeavyShotSeconds", 0f, 2f, "Dauer dieser Vibration");
            NoticeShortSeconds = r.Float("noticeShortSeconds", 0.5f, 20f, "Anzeigedauer unwichtiger Meldungen");
            NoticeSeconds = r.Float("noticeSeconds", 0.5f, 20f, "Anzeigedauer normaler Meldungen");
            NoticeImportantSeconds = r.Float("noticeImportantSeconds", 0.5f, 20f, "Anzeigedauer wichtiger Meldungen");
            SecondsPerLetter = r.Float("secondsPerLetter", 0f, 0.2f,
                "Lesezeit je Buchstabe: Lange Meldungen und Zeilen stehen mindestens so lange");
            GainNumberMin = r.Float("gainNumberMin", 1f, 100f, "weniger Leben oder Schild auf einmal zeigt keine schwebende Zahl");
            NoticeUrgentSeconds = r.Float("noticeUrgentSeconds", 0.5f, 20f, "Anzeigedauer dringender Meldungen, die andere verdrängen");
            KickFactor = r.Float("kickFactor", 0f, 5f, "Faktor von Stärke auf Pixel des Kamerastoßes");
            ThrowExplosiveColor = r.Color("throwExplosiveColor", "Farbe geworfener Sprengsätze");
            ThrowElectricColor = r.Color("throwElectricColor", "Farbe geworfener Schockladungen");
            ThrowFireColor = r.Color("throwFireColor", "Farbe geworfener Brandflaschen");
            BottleColor = r.Color("bottleColor", "Farbe einer leeren Flasche");
            DroneBulletColor = r.Color("droneBulletColor", "Geschossfarbe der Begleitdrohne");
            BossBulletColor = r.Color("bossBulletColor", "Geschossfarbe der Bosse");
            TurretBulletColor = r.Color("turretBulletColor", "Geschossfarbe feindlicher Geschütze");
            TurretAllyBulletColor = r.Color("turretAllyBulletColor", "Geschossfarbe übernommener Geschütze");
            StrongHitDamage = r.Float("strongHitDamage", 1f, 500f, "ab diesem Schaden wackelt das Bild beim eigenen Treffer");
            ShakeStrongHit = r.Float("shakeStrongHit", 0f, 20f, "Stärke bei einem solchen Treffer");
            ShakeKill = r.Float("shakeKill", 0f, 20f, "Stärke, wenn ein Bruder jemanden besiegt");
            ShakeRobotKill = r.Float("shakeRobotKill", 0f, 20f, "Stärke, wenn ein Roboter zerplatzt");
            ShakeHeavyShot = r.Float("shakeHeavyShot", 0f, 20f, "Stärke beim Schuss einer schweren Waffe");
            ShakeOwnHitMin = r.Float("shakeOwnHitMin", 0f, 20f, "kleinste Stärke, wenn ein Bruder getroffen wird");
            ShakeOwnHitPerDamage = r.Float("shakeOwnHitPerDamage", 0f, 1f, "Zuschlag je Schadenspunkt");
            ShakeOwnHitMax = r.Float("shakeOwnHitMax", 0f, 20f, "größte Stärke dabei");
            ShakeExplosionPerRadius = r.Float("shakeExplosionPerRadius", 0f, 1f, "Stärke je Pixel Explosionsradius");
            ShakeExplosionMax = r.Float("shakeExplosionMax", 0f, 40f, "größte Stärke einer Explosion");
            ShakeFarFactor = r.Float("shakeFarFactor", 0f, 1f, "Rest der Stärke, wenn die Explosion weit weg ist");
            ShakeNearPx = r.Float("shakeNearPx", 10f, 3000f, "bis zu diesem Abstand zum nächsten Bruder gilt die volle Stärke");
            ShakeEventMax = r.Float("shakeEventMax", 0f, 20f, "Stärke eines vom Kern verlangten Wackelns bei Stärke 1");
            ExplosionFlash = r.Float("explosionFlash", 0f, 1f, "Bildschirmblitz einer großen Explosion");
            ExplosionFlashFromPx = r.Float("explosionFlashFromPx", 0f, 1000f, "ab diesem Radius blitzt es");
            HurtVignette = r.Float("hurtVignette", 0f, 1f, "rote Randfärbung direkt nach einem Treffer");
            HurtVignetteSeconds = r.Float("hurtVignetteSeconds", 0.05f, 5f, "Abklingen dieser Färbung");
            LowHealthVignette = r.Float("lowHealthVignette", 0f, 1f, "dauerhafte Färbung bei wenig Leben");
            LowHealthFraction = r.Float("lowHealthFraction", 0f, 1f, "Lebensanteil, unter dem sie erscheint");
            DownSaturation = r.Float("downSaturation", 0f, 1f, "Farbigkeit des Bildes, wenn beide am Boden liegen");
            RumbleOwnHit = r.Float("rumbleOwnHit", 0f, 1f, "Vibration, wenn der Bruder getroffen wird");
            RumbleOwnHitSeconds = r.Float("rumbleOwnHitSeconds", 0f, 2f, "Dauer dieser Vibration");
            RumbleLowShare = r.Float("rumbleLowShare", 0f, 1f, "Anteil des schweren Motors");
            HitStopRapidKillSeconds = r.Float("hitStopRapidKillSeconds", 0f, 0.5f,
                "Trefferstopp, wenn Dauerfeuer eine Elite, einen Cyberpsycho oder einen Boss tötet");
            HitStopShotByDamage = r.FloatRows("hitStopShotByDamage", 2, 0f, 500f, 0, 8,
                "Trefferstopp starker Einzelschüsse als [ab Schaden, Sekunden]");
            CorpseThrowPerKnockback = r.Float("corpseThrowPerKnockback", 0f, 1f, "Wurfweite je px/s Rückstoß des letzten Treffers");
            CorpseThrowFromPxPerSecond = r.Float("corpseThrowFromPxPerSecond", 0f, 1000f, "erst ab diesem Rückstoß fliegt ein Besiegter");
            ShakeShot = r.Float("shakeShot", 0f, 20f, "Stärke je Schuss einer gewöhnlichen Waffe");
            ShakeRapidShot = r.Float("shakeRapidShot", 0f, 20f, "Stärke je Schuss einer schnellen Waffe");
            ShakeRapidKill = r.Float("shakeRapidKill", 0f, 20f,
                "Stärke, wenn eine schnelle Waffe Elite, Cyberpsycho oder Boss besiegt; bei allen anderen 0");
            RecoilMinPx = r.Float("recoilMinPx", 0f, 30f, "kleinster Rückstoß der Waffe in der Hand");
            RecoilMaxPx = r.Float("recoilMaxPx", 0f, 30f, "größter Rückstoß der Waffe in der Hand");
            RecoilPerKnockback = r.Float("recoilPerKnockback", 0f, 1f, "Rückstoß in der Hand je px/s Rückstoß am Ziel");
            RecoilPerDamage = r.Float("recoilPerDamage", 0f, 1f, "Rückstoß in der Hand je Schadenspunkt");
            RecoilRapidSeconds = r.Float("recoilRapidSeconds", 0.01f, 1f, "Dauer des Rückstoßes schneller Waffen");
            RecoilSeconds = r.Float("recoilSeconds", 0.01f, 1f, "Dauer des Rückstoßes gewöhnlicher Waffen");
            RecoilHeavySeconds = r.Float("recoilHeavySeconds", 0.01f, 1f, "Dauer des Rückstoßes schwerer Waffen");
            HurtPulseDepth = r.Float("hurtPulseDepth", 0f, 0.5f, "so stark atmet die rote Randfärbung");
            HurtPulsePerSecond = r.Float("hurtPulsePerSecond", 0f, 20f, "Tempo dieses Atmens im Bogenmaß je Sekunde");
            DirectionSeconds = r.Float("directionSeconds", 0.1f, 5f, "Anzeigedauer des Bogens, der zeigt, woher ein Treffer kam");
            DirectionMergeRadians = r.Float("directionMergeRadians", 0f, 3f, "Treffer aus fast derselben Richtung ergeben einen Bogen");
            DirectionFullHealthShare = r.Float("directionFullHealthShare", 0.01f, 1f,
                "ab diesem Anteil des vollen Lebens ist der Bogen am stärksten");
            WordGapSeconds = r.Float("wordGapSeconds", 0.1f, 10f, "so lange kommt dasselbe Wort über derselben Figur nicht noch einmal");
            SignNamesWithinPx = r.Float("signNamesWithinPx", 0f, 2000f,
                "bis zu diesem Abstand zu einem Bruder stehen Namen über Elite-Gegnern");
            SkyFlash = r.Float("skyFlash", 0f, 1f, "Bildschirmblitz beim Wetterleuchten");
            PowerFlash = r.Float("powerFlash", 0f, 1f, "warmer Bildschirmblitz, wenn der Strom zurückkommt");
            SkyFlashColor = r.Color("skyFlashColor", "Farbe des Wetterleuchtens");
            PowerFlashColor = r.Color("powerFlashColor", "Farbe des Blitzes, wenn der Strom zurückkommt");
            HitLook = new HitLookTuning(r.Object("hitLook", "wie eine getroffene Figur aufleuchtet und sich staucht"));
            DirectionArc = new DirectionArcTuning(r.Object("directionArc", "Bogen um einen Bruder: woher der Treffer kam"));
        }

        public float HitStopTimeFactor { get; }
        public float HitStopMaxSeconds { get; }
        public float HitStopGapSeconds { get; }
        public float HitStopCritSeconds { get; }
        public float HitStopMeleeSeconds { get; }
        public float HitStopStrongMeleeSeconds { get; }
        public float StrongMeleeDamage { get; }
        public float HitStopKillSeconds { get; }
        public float HitStopHeavyKillSeconds { get; }
        public float ShakeMaxPx { get; }
        public float ShakeFactor { get; }
        public float ShakeDecayPerSecond { get; }
        public float KickMaxPx { get; }
        public float KickDecayPerSecond { get; }
        public float FlashDecayPerSecond { get; }
        public float NumberMergeSeconds { get; }
        public float NumberGrowMaxSeconds { get; }
        public float NumberStrongFactor { get; }
        public float NumberWeakFactor { get; }
        public float NumberSeconds { get; }
        public float NumberRisePxPerSecond { get; }
        public int NumberSmallMax { get; }
        public int NumberLargeMax { get; }
        public int SignSearchersMax { get; }
        public int SignSuspiciousMax { get; }
        public int SignNamesMax { get; }
        public int SignNamesLateMax { get; }
        public int SignNamesLateFloor { get; }
        public int NumberStackMax { get; }
        public float FlinchGapSeconds { get; }
        public float FlinchMaxSeconds { get; }
        public float CorpseThrowMaxPx { get; }
        public float RumbleHeavyShot { get; }
        public float RumbleHeavyShotSeconds { get; }
        public float NoticeShortSeconds { get; }
        public float NoticeSeconds { get; }
        public float NoticeImportantSeconds { get; }
        public float SecondsPerLetter { get; }
        public float GainNumberMin { get; }
        public float NoticeUrgentSeconds { get; }
        public float KickFactor { get; }
        public ColorRgb ThrowExplosiveColor { get; }
        public ColorRgb ThrowElectricColor { get; }
        public ColorRgb ThrowFireColor { get; }
        public ColorRgb BottleColor { get; }
        public ColorRgb DroneBulletColor { get; }
        public ColorRgb BossBulletColor { get; }
        public ColorRgb TurretBulletColor { get; }
        public ColorRgb TurretAllyBulletColor { get; }
        public float StrongHitDamage { get; }
        public float ShakeStrongHit { get; }
        public float ShakeKill { get; }
        public float ShakeRobotKill { get; }
        public float ShakeHeavyShot { get; }
        public float ShakeOwnHitMin { get; }
        public float ShakeOwnHitPerDamage { get; }
        public float ShakeOwnHitMax { get; }
        public float ShakeExplosionPerRadius { get; }
        public float ShakeExplosionMax { get; }
        public float ShakeFarFactor { get; }
        public float ShakeNearPx { get; }
        public float ShakeEventMax { get; }
        public float ExplosionFlash { get; }
        public float ExplosionFlashFromPx { get; }
        public float HurtVignette { get; }
        public float HurtVignetteSeconds { get; }
        public float LowHealthVignette { get; }
        public float LowHealthFraction { get; }
        public float DownSaturation { get; }
        public float RumbleOwnHit { get; }
        public float RumbleOwnHitSeconds { get; }
        public float RumbleLowShare { get; }
        public float HitStopRapidKillSeconds { get; }
        public IReadOnlyList<IReadOnlyList<float>> HitStopShotByDamage { get; }
        public float CorpseThrowPerKnockback { get; }
        public float CorpseThrowFromPxPerSecond { get; }
        public float ShakeShot { get; }
        public float ShakeRapidShot { get; }
        public float ShakeRapidKill { get; }
        public float RecoilMinPx { get; }
        public float RecoilMaxPx { get; }
        public float RecoilPerKnockback { get; }
        public float RecoilPerDamage { get; }
        public float RecoilRapidSeconds { get; }
        public float RecoilSeconds { get; }
        public float RecoilHeavySeconds { get; }
        public float HurtPulseDepth { get; }
        public float HurtPulsePerSecond { get; }
        public float DirectionSeconds { get; }
        public float DirectionMergeRadians { get; }
        public float DirectionFullHealthShare { get; }
        public float WordGapSeconds { get; }
        public float SignNamesWithinPx { get; }
        public float SkyFlash { get; }
        public float PowerFlash { get; }
        public ColorRgb SkyFlashColor { get; }
        public ColorRgb PowerFlashColor { get; }
        public HitLookTuning HitLook { get; }
        public DirectionArcTuning DirectionArc { get; }
    }

    /// <summary>Hält, wie eine Figur einen einzelnen Treffer zeigt; Feuer und andere Dauerwirkungen zeigen hier nichts.</summary>
    public sealed class HitLookTuning
    {
        internal HitLookTuning(FieldReader r)
        {
            FlashMax = r.Float("flashMax", 0f, 0.7f, "so weiß wird die Silhouette höchstens");
            BigHitDamage = r.Float("bigHitDamage", 0f, 500f, "ab diesem Schaden leuchtet ein Gegner die lange Zeit auf");
            BigFlashSeconds = r.Float("bigFlashSeconds", 0.01f, 1f, "Aufleuchten eines Gegners bei einem großen Treffer");
            SmallFlashSeconds = r.Float("smallFlashSeconds", 0.01f, 1f, "Aufleuchten eines Gegners bei einem kleinen Treffer");
            PlayerFlashSeconds = r.Float("playerFlashSeconds", 0.01f, 1f, "Aufleuchten eines Bruders");
            SquashPerSecond = r.Float("squashPerSecond", 0f, 10f, "Stauchung je Sekunde, die das Aufleuchten noch dauert");
            SquashMax = r.Float("squashMax", 0f, 0.5f, "stärkste Stauchung");
        }

        public float FlashMax { get; }
        public float BigHitDamage { get; }
        public float BigFlashSeconds { get; }
        public float SmallFlashSeconds { get; }
        public float PlayerFlashSeconds { get; }
        public float SquashPerSecond { get; }
        public float SquashMax { get; }
    }

    /// <summary>Hält die Maße des Bogens, der zeigt, woher ein Bruder getroffen wurde.</summary>
    public sealed class DirectionArcTuning
    {
        internal DirectionArcTuning(FieldReader r)
        {
            CenterAboveFootPx = r.Float("centerAboveFootPx", 0f, 200f, "Mitte des Bogens über den Füßen");
            InnerPx = r.Float("innerPx", 5f, 300f, "innerer Rand");
            OuterPx = r.Float("outerPx", 5f, 300f, "äußerer Rand bei einem leichten Treffer");
            OuterStrongPx = r.Float("outerStrongPx", 0f, 200f, "so viel weiter außen liegt er beim stärksten Treffer");
            HalfAngleRadians = r.Float("halfAngleRadians", 0.05f, 3f, "halbe Breite bei einem leichten Treffer");
            HalfAngleStrongRadians = r.Float("halfAngleStrongRadians", 0f, 2f, "so viel breiter ist er beim stärksten Treffer");
            MinStrength = r.Float("minStrength", 0f, 1f, "Stärke des leichtesten Treffers");
            TipPx = r.Float("tipPx", 0f, 100f, "Länge der hellen Spitze");
        }

        public float CenterAboveFootPx { get; }
        public float InnerPx { get; }
        public float OuterPx { get; }
        public float OuterStrongPx { get; }
        public float HalfAngleRadians { get; }
        public float HalfAngleStrongRadians { get; }
        public float MinStrength { get; }
        public float TipPx { get; }
    }
}
