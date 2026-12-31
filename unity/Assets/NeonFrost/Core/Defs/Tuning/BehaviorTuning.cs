using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält, wie sich Figuren verhalten: fliehen, folgen, suchen, nachrücken, warten (tuning/behavior.json).</summary>
    public sealed class BehaviorTuning
    {
        public BehaviorTuning(FieldReader r)
        {
            ViolenceRangePx = r.Float("violenceRangePx", 0f, 2000f, "Unbeteiligte fliehen vor Gewalt in dieser Nähe");
            ViolenceFleeSeconds = r.Float("violenceFleeSeconds", 0f, 60f, "so lange fliehen Zeugen von Gewalt");
            HurtFleeSeconds = r.Float("hurtFleeSeconds", 0f, 60f, "so lange fliehen Unbeteiligte, die selbst getroffen wurden");
            SurpriseReactionSeconds = r.Float("surpriseReactionSeconds", 0f, 5f,
                "wer aus dem Nichts getroffen wird, reagiert frühestens danach");
            SurprisePauseSeconds = r.Float("surprisePauseSeconds", 0f, 5f, "und greift frühestens danach an");
            JoinFightRangePx = r.Float("joinFightRangePx", 0f, 2000f, "ferner mischt sich niemand in einen fremden Kampf ein");
            PsychoFightRangePx = r.Float("psychoFightRangePx", 0f, 2000f, "dasselbe für Cyberpsychos");
            StareTurnRadiansPerSecond = r.Float("stareTurnRadiansPerSecond", 0.1f, 20f,
                "schneller dreht sich niemand zu einem Verdächtigen um");
            BrakeFactor = r.Float("brakeFactor", 1f, 10f, "Bremsen geht so viel schneller als Anlaufen");
            StuckMaxSeconds = r.Float("stuckMaxSeconds", 0.1f, 10f, "mehr Zeit im Feststecken wird nicht gezählt");
            SidestepAfterSeconds = r.Float("sidestepAfterSeconds", 0f, 10f, "wer so lange feststeckt, weicht zur Seite aus");
            SidestepFactor = r.Float("sidestepFactor", 0f, 2f, "Anteil des Seitschritts am gewollten Tempo");
            AllyFollowFromPx = r.Float("allyFollowFromPx", 0f, 1000f, "näher läuft ein Verbündeter nicht auf");
            AllyHurryFromPx = r.Float("allyHurryFromPx", 0f, 2000f, "weiter hinten beeilt er sich");
            BossRightMaxSeconds = r.Float("bossRightMaxSeconds", 1f, 120f, "so lange gilt das Angriffsrecht eines Bosses höchstens");
            BossRethinkSeconds = r.Float("bossRethinkSeconds", 0.05f, 5f, "passt gerade kein Angriff, sieht der Boss danach wieder nach");
            BossSummonPauseSeconds = r.Float("bossSummonPauseSeconds", 0f, 10f, "so lange wartet ein Boss nach dem Ruf nach Helfern");
            BossHelperWakeStepSeconds = r.Float("bossHelperWakeStepSeconds", 0f, 5f,
                "jeder weitere Helfer erwacht so viel später als der vorige");
            ReturnAfterSeconds = r.Float("returnAfterSeconds", 0f, 30f, "wer weggestoßen wurde, sammelt sich erst so lange");
            GuardLookRadians = r.Float("guardLookRadians", 0f, 3.14f, "Blickschwenk einer Wache nach jeder Seite");
            WanderMinPx = r.Float("wanderMinPx", 0f, 1000f, "kürzester Spaziergang Unbeteiligter");
            WanderMaxPx = r.Float("wanderMaxPx", 1f, 2000f, "weitester Spaziergang Unbeteiligter");
            WanderMinSeconds = r.Float("wanderMinSeconds", 0.1f, 60f, "kürzeste Dauer eines Spaziergangs");
            WanderMaxSeconds = r.Float("wanderMaxSeconds", 0.1f, 120f, "längste Dauer eines Spaziergangs");
            WaypointMaxSeconds = r.Float("waypointMaxSeconds", 1f, 120f,
                "ein Punkt der Runde, der so lange nicht erreicht ist, wird übersprungen");
            RepathMinSeconds = r.Float("repathMinSeconds", 0.1f, 10f, "frühestens dann sucht eine Figur einen neuen Weg");
            RepathMaxSeconds = r.Float("repathMaxSeconds", 0.1f, 10f, "spätestens dann sucht sie einen neuen Weg");
            UnreachableSeconds = r.Float("unreachableSeconds", 0.1f, 20f, "nach einem unerreichbaren Ziel wartet sie so lange");
            TurnAroundAfterStuckSeconds = r.Float("turnAroundAfterStuckSeconds", 0f, 10f,
                "wer beim Kreisen so lange feststeckt, wechselt die Seite");
            FleeRethinkSeconds = r.Float("fleeRethinkSeconds", 0.05f, 5f, "Abstand der Entscheidungen auf der Flucht");
            PsychoReactionSeconds = r.Float("psychoReactionSeconds", 0.1f, 5f, "Schreckmoment eines Cyberpsychos");
            PsychoRetrySeconds = r.Float("psychoRetrySeconds", 0.05f, 5f, "ohne Angriffsrecht fragt er danach wieder");
            PsychoLeapStopPx = r.Float("psychoLeapStopPx", 0f, 500f, "so weit vor dem Ziel endet sein Sprung");
            SearchLookRadians = r.Float("searchLookRadians", 0f, 3.14f, "Ausschlag beim Umsehen nach jeder Seite");
            SearchTravelMaxSeconds = r.Float("searchTravelMaxSeconds", 1f, 120f, "so lange darf der Weg zum Suchort dauern");
            ShootRetryMinSeconds = r.Float("shootRetryMinSeconds", 0f, 10f,
                "ein Schütze ohne Angriffsrecht fragt frühestens danach wieder");
            ShootRetryMaxSeconds = r.Float("shootRetryMaxSeconds", 0f, 10f, "und spätestens danach");
            ShootApproachSpeedFactor = r.Float("shootApproachSpeedFactor", 0f, 2f, "Tempo, mit dem ein Schütze nachrückt");
            FlankUntilReachFactor = r.Float("flankUntilReachFactor", 1f, 10f,
                "ein Flankierer kommt von der Seite, bis er auf dieses Vielfache seiner Reichweite heran ist");
            StrikeCircleSpeedFactor = r.Float("strikeCircleSpeedFactor", 0f, 2f, "Tempo beim Kreisen auf dem Wartering");
            StrikeApproachSpeedFactor = r.Float("strikeApproachSpeedFactor", 0f, 2f, "Tempo hinter einem Kameraden, der gerade ausholt");
            HoldBackNearPx = r.Float("holdBackNearPx", 0f, 2000f,
                "wer auf einen Platz im Kampf wartet, weicht bis auf diesen Abstand zurück");
            HoldBackFarPx = r.Float("holdBackFarPx", 0f, 2000f, "wer wartet und weiter weg ist, schließt auf");
            StepForwardPx = r.Float("stepForwardPx", 0f, 2000f, "so nah vor einem Wartenden darf kein Bruder stehen, ohne dass er kämpft");
            StrikeQueueSeconds = r.Float("strikeQueueSeconds", 0f, 5f, "holt schon ein anderer aus, fragt er danach wieder");
            BarkSeconds = r.Float("barkSeconds", 0.5f, 20f, "so lange steht ein Zuruf über dem Kopf");
            SpeechSeconds = r.Float("speechSeconds", 0.5f, 20f, "so lange steht eine Zeile im Gespräch");
            HintSeconds = r.Float("hintSeconds", 0.5f, 30f, "so lange steht ein Hinweis");
        }

        public float ViolenceRangePx { get; }
        public float ViolenceFleeSeconds { get; }
        public float HurtFleeSeconds { get; }
        public float SurpriseReactionSeconds { get; }
        public float SurprisePauseSeconds { get; }
        public float JoinFightRangePx { get; }
        public float PsychoFightRangePx { get; }
        public float StareTurnRadiansPerSecond { get; }
        public float BrakeFactor { get; }
        public float StuckMaxSeconds { get; }
        public float SidestepAfterSeconds { get; }
        public float SidestepFactor { get; }
        public float AllyFollowFromPx { get; }
        public float AllyHurryFromPx { get; }
        public float BossRightMaxSeconds { get; }
        public float BossRethinkSeconds { get; }
        public float BossSummonPauseSeconds { get; }
        public float BossHelperWakeStepSeconds { get; }
        public float ReturnAfterSeconds { get; }
        public float GuardLookRadians { get; }
        public float WanderMinPx { get; }
        public float WanderMaxPx { get; }
        public float WanderMinSeconds { get; }
        public float WanderMaxSeconds { get; }
        public float WaypointMaxSeconds { get; }
        public float RepathMinSeconds { get; }
        public float RepathMaxSeconds { get; }
        public float UnreachableSeconds { get; }
        public float TurnAroundAfterStuckSeconds { get; }
        public float FleeRethinkSeconds { get; }
        public float PsychoReactionSeconds { get; }
        public float PsychoRetrySeconds { get; }
        public float PsychoLeapStopPx { get; }
        public float SearchLookRadians { get; }
        public float SearchTravelMaxSeconds { get; }
        public float ShootRetryMinSeconds { get; }
        public float ShootRetryMaxSeconds { get; }
        public float ShootApproachSpeedFactor { get; }
        public float FlankUntilReachFactor { get; }
        public float StrikeCircleSpeedFactor { get; }
        public float StrikeApproachSpeedFactor { get; }
        public float HoldBackNearPx { get; }
        public float HoldBackFarPx { get; }
        public float StepForwardPx { get; }
        public float StrikeQueueSeconds { get; }
        public float BarkSeconds { get; }
        public float SpeechSeconds { get; }
        public float HintSeconds { get; }
    }
}
