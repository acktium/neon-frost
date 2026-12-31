using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Fahndung: Verbrechen, Sterne und Streifen. Datei: tuning/wanted.json.</summary>
    public sealed class WantedTuning
    {
        internal WantedTuning(FieldReader r)
        {
            StarHeat = r.FloatList("starHeat", 0f, 100f, 1, 6, "Punkte, ab denen es den ersten, zweiten und dritten Stern gibt");
            KillHeat = r.Float("killHeat", 0f, 20f, "Punkte für einen getöteten Unbeteiligten oder Polizisten");
            HitHeat = r.Float("hitHeat", 0f, 20f, "Punkte für einen Treffer");
            TheftHeat = r.Float("theftHeat", 0f, 20f, "Punkte für Diebstahl");
            PoliceKillExtraHeat = r.Float("policeKillExtraHeat", 0f, 20f, "zusätzliche Punkte für einen getöteten Polizisten");
            PoliceHitExtraHeat = r.Float("policeHitExtraHeat", 0f, 20f, "zusätzliche Punkte für einen getroffenen Polizisten");
            SameVictimSeconds = r.Float("sameVictimSeconds", 0f, 60f, "so lange zählen weitere Treffer am selben Opfer nicht");
            WitnessRangePx = r.Float("witnessRangePx", 0f, 3000f, "so weit sehen Zeugen eine Tat, mit Sichtlinie");
            UnseenFactor = r.Float("unseenFactor", 0f, 1f, "Faktor auf die Punkte ohne Zeugen");
            ManyWitnesses = r.Int("manyWitnesses", 1, 50, "ab so vielen Zeugen gelten mehr Punkte");
            ManyWitnessesFactor = r.Float("manyWitnessesFactor", 1f, 5f, "Faktor bei vielen Zeugen");
            ChaseSeconds = r.Float("chaseSeconds", 0f, 600f, "fester Teil der Fahndungsdauer nach einer Tat");
            ChaseSecondsPerStar = r.Float("chaseSecondsPerStar", 0f, 600f, "zusätzliche Fahndungsdauer je Stern");
            NextStarSeconds = r.Float("nextStarSeconds", 0f, 600f, "fester Teil der Zeit, bis der nächste Stern fällt");
            NextStarSecondsPerStar = r.Float("nextStarSecondsPerStar", 0f, 600f, "zusätzliche Zeit je verbliebenem Stern");
            HeatDecayDelaySeconds = r.Float("heatDecayDelaySeconds", 0f, 600f, "ohne Stern: Zeit ohne Tat, bis Punkte verfallen");
            HeatDecayPerSecond = r.Float("heatDecayPerSecond", 0f, 5f, "ohne Stern: verfallende Punkte je Sekunde");
            KnownSeconds = r.Float("knownSeconds", 0f, 120f, "so lange kennt die Polizei einen gesehenen Ort");
            KnownSecondsPerStar = r.Float("knownSecondsPerStar", 0f, 120f, "zusätzlich je Stern");
            CrimeSceneSeconds = r.Float("crimeSceneSeconds", 0f, 120f, "so lange kennt sie einen Tatort, den Zeugen melden");
            MaxActivePolice = r.Int("maxActivePolice", 1, 20, "höchstens so viele Polizisten der Fahndung zugleich");
            FirstPatrolMinSeconds = r.Float("firstPatrolMinSeconds", 0f, 120f,
                "früheste Meldung der ersten Streife nach dem ersten Stern");
            FirstPatrolMaxSeconds = r.Float("firstPatrolMaxSeconds", 0f, 120f, "späteste Meldung der ersten Streife");
            PatrolGapMinSeconds = r.Float("patrolGapMinSeconds", 0f, 600f, "kürzester Abstand zweier Streifen");
            PatrolGapMaxSeconds = r.Float("patrolGapMaxSeconds", 0f, 600f, "längster Abstand zweier Streifen");
            PatrolWarningSeconds = r.Float("patrolWarningSeconds", 0f, 60f, "Vorwarnung vor jeder Streife");
            PatrolEntryMinPx = r.Float("patrolEntryMinPx", 100f, 3000f, "Streifen erscheinen mindestens so weit vom gesuchten Bruder");
            PatrolEntryMaxPx = r.Float("patrolEntryMaxPx", 100f, 3000f, "und höchstens so weit");
            PatrolBrotherMinPx = r.Float("patrolBrotherMinPx", 100f, 3000f, "Abstand der Streifen zu beiden Brüdern");
            PatrolSearchSeconds = r.Float("patrolSearchSeconds", 0f, 120f, "so lange sucht eine Streife am gemeldeten Ort");
            VehicleSpeedPxPerSecond = r.Float("vehicleSpeedPxPerSecond", 20f, 400f, "Tempo der Streifenwagen");
            VehicleAccelerationPxPerSecond = r.Float("vehicleAccelerationPxPerSecond", 20f, 1000f,
                "Tempozuwachs der Streifenwagen je Sekunde");
            VehicleBrakePxPerSecond = r.Float("vehicleBrakePxPerSecond", 20f, 2000f, "Tempoabbau der Streifenwagen je Sekunde");
            HeatAboveTop = r.Float("heatAboveTop", 0f, 50f, "so viele Punkte über dem letzten Stern werden höchstens gezählt");
            ContactSeconds = r.Float("contactSeconds", 0f, 600f,
                "so lange dauert die Fahndung mindestens noch, solange ein Polizist die Brüder sieht");
            ContactSecondsPerStar = r.Float("contactSecondsPerStar", 0f, 600f, "zusätzlich je Stern");
            SwatFromFloor = r.Int("swatFromFloor", 1, 20, "ab dieser Ebene kommt die Spezialeinheit bei weniger Sternen und zahlreicher");
            SwatFromStars = r.Int("swatFromStars", 1, 6, "ab swatFromFloor: bei so vielen Sternen ist einer der Spezialeinheit dabei");
            SwatSquadFromStars = r.Int("swatSquadFromStars", 1, 6,
                "ab so vielen Sternen besteht die Streife vor allem aus der Spezialeinheit");
            SeenScatterPx = r.Float("seenScatterPx", 0f, 1000f, "Umkreis der Suche, solange ein Polizist die Brüder sieht");
            PatrolScatterPx = r.Float("patrolScatterPx", 0f, 1000f, "Umkreis der Suche an einem frisch gemeldeten Ort");
            SearchScatterPx = r.Float("searchScatterPx", 0f, 1000f, "Umkreis der Suche, wenn die Meldung alt ist");
            VehicleLeaveSpeedPxPerSecond = r.Float("vehicleLeaveSpeedPxPerSecond", 20f, 400f, "Tempo beim Wegfahren");
            VehicleMaxCount = r.Int("vehicleMaxCount", 0, 10, "höchstens so viele Streifenwagen zugleich");
            VehicleWaitSeconds = r.Float("vehicleWaitSeconds", 0f, 60f, "so lange halten sie am Ziel");
            VehicleBlockedSeconds = r.Float("vehicleBlockedSeconds", 0f, 30f, "so lange blockiert, steigen die Leute früher aus");
            VehicleBrakeAheadPx = r.Float("vehicleBrakeAheadPx", 50f, 600f, "so weit vor einem Bruder bremsen sie");
            PatrolRetrySeconds = r.Float("patrolRetrySeconds", 0.1f, 60f,
                "ohne freien Platz außer Sicht wird eine Streife danach neu gesucht");
            VehicleNearerEndChance = r.Float("vehicleNearerEndChance", 0f, 1f, "so oft kommt ein Wagen vom näheren Ende der Straße");
            VehicleColumnRunSeconds = r.Float("vehicleColumnRunSeconds", 0.5f, 30f,
                "eine Kolonne beginnt höchstens so viele Sekunden Fahrt entfernt");
            VehicleForgottenSeconds = r.Float("vehicleForgottenSeconds", 10f, 600f,
                "ein festsitzender Wagen verschwindet danach, wenn niemand in der Nähe ist");
            VehicleLongestSeconds = r.Float("vehicleLongestSeconds", 10f, 900f, "spätestens danach verschwindet er");
            RaidFromStars = r.Int("raidFromStars", 1, 6, "ab so vielen Sternen wird ab und zu aus einer Streife eine Razzia");
            RaidGapMinSeconds = r.Float("raidGapMinSeconds", 0f, 900f, "kürzester Abstand zweier Razzien");
            RaidGapMaxSeconds = r.Float("raidGapMaxSeconds", 0f, 900f, "längster Abstand zweier Razzien");
            RaidRangePx = r.Float("raidRangePx", 0f, 2000f, "so weit um den gemeldeten Ort sieht sie in Verstecken nach");
        }

        public int RaidFromStars { get; }
        public float RaidGapMinSeconds { get; }
        public float RaidGapMaxSeconds { get; }
        public float RaidRangePx { get; }
        public float PatrolRetrySeconds { get; }
        public float VehicleNearerEndChance { get; }
        public float VehicleColumnRunSeconds { get; }
        public float VehicleForgottenSeconds { get; }
        public float VehicleLongestSeconds { get; }
        public IReadOnlyList<float> StarHeat { get; }
        public float KillHeat { get; }
        public float HitHeat { get; }
        public float TheftHeat { get; }
        public float PoliceKillExtraHeat { get; }
        public float PoliceHitExtraHeat { get; }
        public float SameVictimSeconds { get; }
        public float WitnessRangePx { get; }
        public float UnseenFactor { get; }
        public int ManyWitnesses { get; }
        public float ManyWitnessesFactor { get; }
        public float ChaseSeconds { get; }
        public float ChaseSecondsPerStar { get; }
        public float NextStarSeconds { get; }
        public float NextStarSecondsPerStar { get; }
        public float HeatDecayDelaySeconds { get; }
        public float HeatDecayPerSecond { get; }
        public float KnownSeconds { get; }
        public float KnownSecondsPerStar { get; }
        public float CrimeSceneSeconds { get; }
        public int MaxActivePolice { get; }
        public float FirstPatrolMinSeconds { get; }
        public float FirstPatrolMaxSeconds { get; }
        public float PatrolGapMinSeconds { get; }
        public float PatrolGapMaxSeconds { get; }
        public float PatrolWarningSeconds { get; }
        public float PatrolEntryMinPx { get; }
        public float PatrolEntryMaxPx { get; }
        public float PatrolBrotherMinPx { get; }
        public float PatrolSearchSeconds { get; }
        public float VehicleSpeedPxPerSecond { get; }
        public float VehicleAccelerationPxPerSecond { get; }
        public float VehicleBrakePxPerSecond { get; }
        public float HeatAboveTop { get; }
        public float ContactSeconds { get; }
        public float ContactSecondsPerStar { get; }
        public int SwatFromFloor { get; }
        public int SwatFromStars { get; }
        public int SwatSquadFromStars { get; }
        public float SeenScatterPx { get; }
        public float PatrolScatterPx { get; }
        public float SearchScatterPx { get; }
        public float VehicleLeaveSpeedPxPerSecond { get; }
        public int VehicleMaxCount { get; }
        public float VehicleWaitSeconds { get; }
        public float VehicleBlockedSeconds { get; }
        public float VehicleBrakeAheadPx { get; }
    }
}
