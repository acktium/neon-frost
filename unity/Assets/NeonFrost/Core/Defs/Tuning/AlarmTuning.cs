using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Alarm, Funkmeldung und Verstärkung. Datei: tuning/alarm.json.</summary>
    public sealed class AlarmTuning
    {
        internal AlarmTuning(FieldReader r)
        {
            AlarmSeconds = r.Float("alarmSeconds", 1f, 120f, "Dauer eines Alarms");
            AlarmRadiusPx = r.Float("alarmRadiusPx", 50f, 5000f, "so weit weckt ein Alarm Gegner");
            CallSeconds = r.Float("callSeconds", 0f, 20f, "Funkruf eines Menschen, bis die Meldung ankommt; Betäuben bricht ihn ab");
            RobotCallSeconds = r.Float("robotCallSeconds", 0f, 20f, "Funkruf eines Roboters");
            ShoutRadiusPx = r.Float("shoutRadiusPx", 0f, 2000f, "so weit hört man den Ruf sofort");
            RadioRadiusPx = r.Float("radioRadiusPx", 0f, 5000f, "so weit reicht die Funkmeldung");
            CallCooldownSeconds = r.Float("callCooldownSeconds", 0f, 120f, "Pause bis zum nächsten Funkruf");
            ReinforcementNoise = r.Float("reinforcementNoise", 0f, 100f, "gesammelter Lärm im Sperrbereich, der Verstärkung ruft");
            ReinforcementNoiseDecayPerSecond = r.Float("reinforcementNoiseDecayPerSecond", 0f, 20f,
                "Lärm, der je Sekunde vergessen wird");
            ReinforcementExplosionNoise = r.Float("reinforcementExplosionNoise", 0f, 100f, "Lärm einer Explosion");
            ReinforcementMinNoiseRadiusPx = r.Float("reinforcementMinNoiseRadiusPx", 0f, 3000f,
                "erst ab dieser Hörweite zählt ein Schuss");
            ReinforcementEtaSeconds = r.Float("reinforcementEtaSeconds", 1f, 120f, "angesagte Zeit bis zur Ankunft");
            ReinforcementCount = r.Int("reinforcementCount", 1, 10, "Gegner je Verstärkung");
            ReinforcementLateFloor = r.Int("reinforcementLateFloor", 1, 20, "ab dieser Ebene kommt einer mehr");
            ReinforcementHeavyFloor = r.Int("reinforcementHeavyFloor", 1, 20, "ab dieser Ebene ist ein Schwerer dabei");
            ReinforcementMinDistancePx = r.Float("reinforcementMinDistancePx", 0f, 3000f,
                "so weit entfernt von jedem Bruder kommt sie herein");
            TurretsHostileFromFloor = r.Int("turretsHostileFromFloor", 1, 20, "ab dieser Ebene schießen Geschütze auch ohne Alarm");
            GangHostileFromFloor = r.Int("gangHostileFromFloor", 1, 20, "ab dieser Ebene greifen Gangs ohne Anlass an");
            CorpHostileFromFloor = r.Int("corpHostileFromFloor", 1, 20, "ab dieser Ebene greifen Konzernwachen ohne Anlass an");
            GangCallFactor = r.Float("gangCallFactor", 0f, 5f, "Zeitfaktor auf den Funkruf einer Gang");
            ReinforcementNoisePerShot = r.Float("reinforcementNoisePerShot", 0f, 20f,
                "Lärm eines Schusses, geteilt durch die Schüsse je Sekunde; höchstens 1");
            ReinforcementSearchSeconds = r.Float("reinforcementSearchSeconds", 0f, 120f,
                "so lange sucht die Verstärkung am gemeldeten Ort");
            ReinforcementEntryMinPx = r.Float("reinforcementEntryMinPx", 0f, 3000f,
                "die Tür, durch die Verstärkung kommt, liegt mindestens so weit vom gemeldeten Ort");
            ReinforcementEntryMaxPx = r.Float("reinforcementEntryMaxPx", 0f, 3000f, "und höchstens so weit");
            ReinforcementOpenMinPx = r.Float("reinforcementOpenMinPx", 0f, 3000f,
                "ohne passende Tür: kleinster Abstand des Eingangs zum gemeldeten Ort");
            ReinforcementOpenMaxPx = r.Float("reinforcementOpenMaxPx", 0f, 3000f, "ohne passende Tür: größter Abstand");
            ReinforcementRetrySeconds = r.Float("reinforcementRetrySeconds", 0.1f, 60f,
                "ohne freien Eingang: Zeit bis zum nächsten Versuch");
            ReinforcementRetryMax = r.Int("reinforcementRetryMax", 0, 20, "so viele weitere Versuche, dann kommt sie nicht durch");
            ReinforcementReminderSeconds = r.Float("reinforcementReminderSeconds", 0f, 120f,
                "so lange vor der Ankunft kommt die zweite Ansage");
            LoudShotMinPerSecond = r.Float("loudShotMinPerSecond", 0.05f, 10f,
                "ein lauter Schuss zählt umso weniger, je schneller die Waffe feuert; langsamer als so zählt keiner mehr");
            ReinforcementHeavyEvery = r.Int("reinforcementHeavyEvery", 1, 20, "jeder wievielte Mann der Verstärkung ein Schwerer ist");
        }

        public float LoudShotMinPerSecond { get; }
        public int ReinforcementHeavyEvery { get; }
        public float AlarmSeconds { get; }
        public float AlarmRadiusPx { get; }
        public float CallSeconds { get; }
        public float RobotCallSeconds { get; }
        public float ShoutRadiusPx { get; }
        public float RadioRadiusPx { get; }
        public float CallCooldownSeconds { get; }
        public float ReinforcementNoise { get; }
        public float ReinforcementNoiseDecayPerSecond { get; }
        public float ReinforcementExplosionNoise { get; }
        public float ReinforcementMinNoiseRadiusPx { get; }
        public float ReinforcementEtaSeconds { get; }
        public int ReinforcementCount { get; }
        public int ReinforcementLateFloor { get; }
        public int ReinforcementHeavyFloor { get; }
        public float ReinforcementMinDistancePx { get; }
        public int TurretsHostileFromFloor { get; }
        public int GangHostileFromFloor { get; }
        public int CorpHostileFromFloor { get; }
        public float GangCallFactor { get; }
        public float ReinforcementNoisePerShot { get; }
        public float ReinforcementSearchSeconds { get; }
        public float ReinforcementEntryMinPx { get; }
        public float ReinforcementEntryMaxPx { get; }
        public float ReinforcementOpenMinPx { get; }
        public float ReinforcementOpenMaxPx { get; }
        public float ReinforcementRetrySeconds { get; }
        public int ReinforcementRetryMax { get; }
        public float ReinforcementReminderSeconds { get; }
    }
}
