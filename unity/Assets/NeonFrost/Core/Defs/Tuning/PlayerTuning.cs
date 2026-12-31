using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Bewegung, Rolle, Zielhilfe und Eingabepuffer der Brüder. Datei: tuning/player.json.</summary>
    public sealed class PlayerTuning
    {
        internal PlayerTuning(FieldReader r)
        {
            CollisionRadiusFactor = r.Float("collisionRadiusFactor", 0.3f, 1f, "Körperradius an Wänden als Anteil des Trefferradius");
            RadiusPx = r.Float("radiusPx", 6f, 30f, "Trefferradius eines Bruders");
            AccelerationPerSecond = r.Float("accelerationPerSecond", 1f, 60f, "Annäherung an das Wunschtempo je Sekunde beim Anlaufen");
            BrakingPerSecond = r.Float("brakingPerSecond", 1f, 60f, "Annäherung an den Stillstand je Sekunde beim Loslassen");
            IceAccelerationPerSecond = r.Float("iceAccelerationPerSecond", 0.5f, 60f, "wie accelerationPerSecond, auf Eis");
            IceBrakingPerSecond = r.Float("iceBrakingPerSecond", 0.5f, 60f, "wie brakingPerSecond, auf Eis");
            RollStartPxPerSecond = r.Float("rollStartPxPerSecond", 100f, 1200f, "Tempo zu Beginn der Rolle");
            RollEndPxPerSecond = r.Float("rollEndPxPerSecond", 100f, 1200f, "Tempo am Ende der Rolle");
            RollSeconds = r.Float("rollSeconds", 0.1f, 1f, "Dauer der Rolle");
            RollInvulnerableSeconds = r.Float("rollInvulnerableSeconds", 0f, 1f, "Unverwundbarkeit ab Beginn der Rolle");
            RollCooldownSeconds = r.Float("rollCooldownSeconds", 0.1f, 5f, "Wartezeit zwischen zwei Rollen");
            RollExitSpeedFactor = r.Float("rollExitSpeedFactor", 0f, 1f, "Anteil des Tempos, der nach der Rolle bleibt");
            LeapWindowSeconds = r.Float("leapWindowSeconds", 0f, 2f, "so lange nach der Rolle wird Nahkampf zum Sprunghieb");
            LeapDamageFactor = r.Float("leapDamageFactor", 1f, 3f, "Schadensfaktor des Sprunghiebs, zählt unter den Schadensdeckel");
            LeapReachFactor = r.Float("leapReachFactor", 1f, 3f, "Reichweitenfaktor des Sprunghiebs");
            LeapSpeedPxPerSecond = r.Float("leapSpeedPxPerSecond", 0f, 1500f, "Satz nach vorn beim Sprunghieb");
            LeapInvulnerableSeconds = r.Float("leapInvulnerableSeconds", 0f, 1f, "Unverwundbarkeit beim Sprunghieb");
            LeapKnockbackFactor = r.Float("leapKnockbackFactor", 1f, 5f, "Faktor auf den Rückstoß beim Sprunghieb");
            LeapKnockbackBonusPxPerSecond = r.Float("leapKnockbackBonusPxPerSecond", 0f, 1000f, "zusätzlicher Rückstoß beim Sprunghieb");
            SwingSeconds = r.Float("swingSeconds", 0.05f, 1f, "sichtbare Dauer eines Schwungs, so lange werden Kugeln abgewehrt");
            PartialReloadFactor = r.Float("partialReloadFactor", 0.1f, 1f,
                "Faktor auf die Nachladezeit, wenn das Magazin nicht leer ist");
            SneakSpeedFactor = r.Float("sneakSpeedFactor", 0.1f, 1f, "Tempofaktor beim Schleichen");
            StepNoiseRadiusPx = r.Float("stepNoiseRadiusPx", 0f, 500f, "Hörweite der Schritte");
            StepDistancePx = r.Float("stepDistancePx", 20f, 200f, "Strecke zwischen zwei Schritten");
            AimAssistRangePx = r.Float("aimAssistRangePx", 0f, 1500f, "Reichweite der Zielhilfe");
            AimAssistStickDegrees = r.Float("aimAssistStickDegrees", 0f, 90f,
                "Kegel der Zielhilfe nach jeder Seite beim Zielen mit dem Stick");
            AimAssistMoveDegrees = r.Float("aimAssistMoveDegrees", 0f, 90f,
                "Kegel der Zielhilfe nach jeder Seite, wenn nur gelaufen wird");
            AimAssistPxPerDegree = r.Float("aimAssistPxPerDegree", 1f, 500f,
                "so viele Pixel Entfernung wiegen einen Grad Abweichung auf");
            MuzzleOffsetPx = r.Float("muzzleOffsetPx", 0f, 60f, "Abstand der Mündung vom Körper");
            AutoReloadDelaySeconds = r.Float("autoReloadDelaySeconds", 0f, 20f,
                "Zeit ohne Schuss, bis ein angebrochenes Magazin von selbst nachlädt");
            BufferSeconds = r.Float("bufferSeconds", 0f, 1f, "so lange wartet eine zu früh gedrückte Taste");
            InteractBufferSeconds = r.Float("interactBufferSeconds", 0f, 1f, "so lange wartet Interagieren");
            FireBufferMaxSeconds = r.Float("fireBufferMaxSeconds", 0f, 5f, "längste Wartezeit eines zu früh gedrückten Schusses");
            FireBufferMinSeconds = r.Float("fireBufferMinSeconds", 0f, 5f, "kürzeste Wartezeit eines zu früh gedrückten Schusses");
            FloorStartHealthFraction = r.Float("floorStartHealthFraction", 0f, 1f,
                "mindestens dieser Lebensanteil beim Betreten einer Ebene");
            FloorStartInvulnerableSeconds = r.Float("floorStartInvulnerableSeconds", 0f, 10f,
                "Unverwundbarkeit beim Betreten einer Ebene");
            KeepTogetherWidthPx = r.Float("keepTogetherWidthPx", 400f, 3000f,
                "Bildmodus Nie geteilt: größter Abstand der Brüder nach links und rechts");
            KeepTogetherHeightPx = r.Float("keepTogetherHeightPx", 200f, 2000f,
                "Bildmodus Nie geteilt: größter Abstand der Brüder nach oben und unten");
            KeepTogetherSoftPx = r.Float("keepTogetherSoftPx", 1f, 500f,
                "Bildmodus Nie geteilt: auf dieser letzten Strecke wird man sanft langsamer");
            AimAssistIdleDegrees = r.Float("aimAssistIdleDegrees", 0f, 90f,
                "Kegel der Zielhilfe nach jeder Seite im Stand ohne Eingabe");
            AimAssistHoldDegrees = r.Float("aimAssistHoldDegrees", 0f, 45f,
                "so viele Grad hält die Zielhilfe ihr Ziel länger fest, damit sie nicht springt");
            RollBufferMinSeconds = r.Float("rollBufferMinSeconds", 0f, 1f,
                "kürzeste Wartezeit einer zu früh gedrückten Rolle");
            AbilityBufferMaxSeconds = r.Float("abilityBufferMaxSeconds", 0f, 2f,
                "längste Wartezeit einer zu früh gedrückten Fähigkeit");
            ChargeSlowAfterSeconds = r.Float("chargeSlowAfterSeconds", 0f, 2f,
                "ab dieser Ladung macht eine Ladewaffe langsam");
            ChargeLossFactor = r.Float("chargeLossFactor", 0f, 20f,
                "so viel schneller sinkt die Ladung beim Loslassen, als sie steigt");
            EmptyClickGapSeconds = r.Float("emptyClickGapSeconds", 0f, 5f,
                "Mindestabstand zweier Klicks an einer leeren Waffe");
            QuietMeleeNoisePx = r.Float("quietMeleeNoisePx", 0f, 1000f,
                "bis zu dieser Hörweite macht ein Schlag gar kein Geräusch");
            UnarmedWeapon = r.Key("unarmedWeapon", ContentKinds.Weapons, "Schlag, solange die eigene Nahkampfwaffe überhitzt ist");
            DistractRangePx = r.Float("distractRangePx", 50f, 1000f,
                "Wurfweite der Ablenkung");
            DistractSpeedPxPerSecond = r.Float("distractSpeedPxPerSecond", 50f, 2000f,
                "Wurftempo der Ablenkung");
            DistractCooldownSeconds = r.Float("distractCooldownSeconds", 0f, 60f,
                "Wartezeit bis zur nächsten Ablenkung");
            DistractNoiseRadiusPx = r.Float("distractNoiseRadiusPx", 0f, 2000f,
                "Hörweite des Aufpralls der Ablenkung");
            DistractSprite = r.Key("distractSprite", ContentKinds.Sprites, "Bild der geworfenen Flasche");
            FireBufferExtraSeconds = r.Float("fireBufferExtraSeconds", 0f, 1f,
                "so viel länger als die Restpause bleibt ein Schuss vorgemerkt");
            BufferExtraSeconds = r.Float("bufferExtraSeconds", 0f, 1f, "dasselbe für Schlag, Rolle und Fähigkeit");
            WineSwayRadiansPerSecond = r.Float("wineSwayRadiansPerSecond", 0f, 30f, "Tempo des Schwankens durch Glühwein");
            StandStillPxPerSecond = r.Float("standStillPxPerSecond", 0f, 100f, "darunter gilt ein Bruder ohne Eingabe als stehend");
        }

        public float FireBufferExtraSeconds { get; }
        public float BufferExtraSeconds { get; }
        public float WineSwayRadiansPerSecond { get; }
        public float StandStillPxPerSecond { get; }
        public float CollisionRadiusFactor { get; }
        public float RadiusPx { get; }
        public float AccelerationPerSecond { get; }
        public float BrakingPerSecond { get; }
        public float IceAccelerationPerSecond { get; }
        public float IceBrakingPerSecond { get; }
        public float RollStartPxPerSecond { get; }
        public float RollEndPxPerSecond { get; }
        public float RollSeconds { get; }
        public float RollInvulnerableSeconds { get; }
        public float RollCooldownSeconds { get; }
        public float RollExitSpeedFactor { get; }
        public float LeapWindowSeconds { get; }
        public float LeapDamageFactor { get; }
        public float LeapReachFactor { get; }
        public float LeapSpeedPxPerSecond { get; }
        public float LeapInvulnerableSeconds { get; }
        public float LeapKnockbackFactor { get; }
        public float LeapKnockbackBonusPxPerSecond { get; }
        public float SwingSeconds { get; }
        public float PartialReloadFactor { get; }
        public float SneakSpeedFactor { get; }
        public float StepNoiseRadiusPx { get; }
        public float StepDistancePx { get; }
        public float AimAssistRangePx { get; }
        public float AimAssistStickDegrees { get; }
        public float AimAssistMoveDegrees { get; }
        public float AimAssistPxPerDegree { get; }
        public float MuzzleOffsetPx { get; }
        public float AutoReloadDelaySeconds { get; }
        public float BufferSeconds { get; }
        public float InteractBufferSeconds { get; }
        public float FireBufferMaxSeconds { get; }
        public float FireBufferMinSeconds { get; }
        public float FloorStartHealthFraction { get; }
        public float FloorStartInvulnerableSeconds { get; }
        public float KeepTogetherWidthPx { get; }
        public float KeepTogetherHeightPx { get; }
        public float KeepTogetherSoftPx { get; }
        public float AimAssistIdleDegrees { get; }
        public float AimAssistHoldDegrees { get; }
        public float RollBufferMinSeconds { get; }
        public float AbilityBufferMaxSeconds { get; }
        public float ChargeSlowAfterSeconds { get; }
        public float ChargeLossFactor { get; }
        public float EmptyClickGapSeconds { get; }
        public float QuietMeleeNoisePx { get; }
        public string UnarmedWeapon { get; }
        public float DistractRangePx { get; }
        public float DistractSpeedPxPerSecond { get; }
        public float DistractCooldownSeconds { get; }
        public float DistractNoiseRadiusPx { get; }
        public string DistractSprite { get; }
    }
}
