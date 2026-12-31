using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Reviere und Bandenkrieg. Datei: tuning/gangs.json.</summary>
    public sealed class GangTuning
    {
        internal GangTuning(FieldReader r)
        {
            TerritoryRadiusPx = r.Float("territoryRadiusPx", 50f, 1000f, "Radius eines Reviers");
            WarningSeconds = r.Float("warningSeconds", 0f, 30f, "Zeit zum Verschwinden nach der Warnung");
            WarningPauseSeconds = r.Float("warningPauseSeconds", 0f, 60f, "Schonzeit nach dem Verlassen");
            TollCredits = r.Int("tollCredits", 0, 5000, "Wegezoll, fester Teil");
            TollCreditsPerFloor = r.Int("tollCreditsPerFloor", 0, 1000, "Wegezoll je Ebene");
            WarChance = r.Float("warChance", 0f, 1f, "Anteil der Ebenen, auf denen der Krieg von selbst beginnt");
            WarMaxSeconds = r.Float("warMaxSeconds", 5f, 600f, "längste Dauer eines Bandenkriegs");
            WarDamageFactor = r.Float("warDamageFactor", 0f, 5f, "Schadensfaktor zwischen den Gangs");
            WarHealthFactor = r.Float("warHealthFactor", 0.1f, 5f, "Lebensfaktor der Kämpfer");
            WarRewardCredits = r.Int("warRewardCredits", 0, 5000, "Lohn für den Sieg der eigenen Seite, fester Teil");
            WarRewardCreditsPerFloor = r.Int("warRewardCreditsPerFloor", 0, 1000, "Lohn je Ebene");
            FightersPerSide = r.Int("fightersPerSide", 1, 20, "Kämpfer je Seite auf den ersten Ebenen");
            WarningLeaveExtraPx = r.Float("warningLeaveExtraPx", 0f, 500f, "so viel weiter muss man nach der Warnung weggehen");
            TalkPauseSeconds = r.Float("talkPauseSeconds", 0f, 120f, "Schonzeit, nachdem jemand mit ihnen geredet hat");
            HintDistancePx = r.Float("hintDistancePx", 0f, 3000f, "ab dieser Nähe erklärt ein Hinweis das Revier");
            AttackNoticePx = r.Float("attackNoticePx", 0f, 3000f, "so nah muss ein Bruder sein, damit ihr Angriff gemeldet wird");
            TreasuryCredits = r.Int("treasuryCredits", 0, 5000, "Kasse einer ausgelöschten Gang, fester Teil");
            TreasuryCreditsPerFloor = r.Int("treasuryCreditsPerFloor", 0, 1000, "Kasse je Ebene");
            SecondFighterFromFloor = r.Int("secondFighterFromFloor", 1, 20, "ab dieser Ebene kämpft je Seite einer mehr");
            ThirdFighterFromFloor = r.Int("thirdFighterFromFloor", 1, 20, "ab dieser Ebene noch einer");
            CorpRivalFromFloor = r.Int("corpRivalFromFloor", 1, 20, "ab dieser Ebene kämpft der Konzern statt der zweiten Gang");
            CorpHeavyFromFloor = r.Int("corpHeavyFromFloor", 1, 20, "ab dieser Ebene führt ein Schwerer die Leute des Konzerns an");
            OrderedWarSeconds = r.Float("orderedWarSeconds", 0f, 120f, "so bald beginnt ein Krieg, für den die Brüder angeheuert wurden");
            WarDistanceMinPx = r.Float("warDistanceMinPx", 0f, 3000f, "kleinster Abstand des Kriegs zum nächsten Bruder");
            WarDistanceMaxPx = r.Float("warDistanceMaxPx", 0f, 5000f, "größter Abstand");
            WarDecidedSeconds = r.Float("warDecidedSeconds", 0f, 60f, "so lange läuft er weiter, wenn eine Seite am Ende ist");
            WarBarkSeconds = r.Float("warBarkSeconds", 0.5f, 60f, "Abstand der Schlachtrufe");
            WarUnseenPx = r.Float("warUnseenPx", 0f, 5000f, "weiter weg sieht kein Bruder zu");
            WarUnseenDelaySeconds = r.Float("warUnseenDelaySeconds", 0f, 120f, "so lange dauert ein unbeobachteter Krieg mindestens");
            WarUnseenFallSeconds = r.Float("warUnseenFallSeconds", 0.5f, 60f, "danach fällt unbeobachtet alle so viele Sekunden einer");
            WarChestCredits = r.Int("warChestCredits", 0, 5000, "Kriegskasse am Ort des Kriegs, fester Teil");
            WarChestCreditsPerFloor = r.Int("warChestCreditsPerFloor", 0, 1000, "Kriegskasse je Ebene");
            PoliceCount = r.Int("policeCount", 0, 6, "so viele Polizisten kommen nach dem Krieg");
            PoliceStaySeconds = r.Float("policeStaySeconds", 0f, 120f, "so lange sehen sie sich um");
            PoliceLeaveSeconds = r.Float("policeLeaveSeconds", 0f, 120f, "danach höchstens so lange, bis sie wieder in den Wagen sitzen");
            PoliceStreetPx = r.Float("policeStreetPx", 0f, 3000f, "so nah muss eine Straße liegen, damit sie im Wagen kommen");
            PoliceOnFootMax = r.Int("policeOnFootMax", 0, 6, "höchstens so viele kommen, wenn es keine Straße gibt");
            PoliceArrivalMaxSeconds = r.Float("policeArrivalMaxSeconds", 0f, 120f,
                "kommt der Wagen nicht durch, warten sie höchstens so lange");
            WarFallenCreditsMin = r.Int("warFallenCreditsMin", 0, 500, "Credits eines unbeobachtet Gefallenen, mindestens");
            WarFallenCreditsMax = r.Int("warFallenCreditsMax", WarFallenCreditsMin, 500, "höchstens");
            WarFleeBarkChance = r.Float("warFleeBarkChance", 0f, 1f, "Anteil der Kämpfer, die auf der Flucht vor der Polizei rufen");
            WarShooterEvery = r.Int("warShooterEvery", 2, 20, "jeder wievielte Kämpfer schießt; die anderen schlagen zu");
            WarJoinRangePx = r.Float("warJoinRangePx", 0f, 2000f, "wer keinen Gegner sieht, nimmt den nächsten in dieser Nähe");
            PoliceRetrySeconds = r.Float("policeRetrySeconds", 0.1f, 30f, "ohne freien Weg wird die Polizei danach neu gesucht");
            PoliceChoosySeconds = r.Float("policeChoosySeconds", 0f, 60f, "so lange nur außer Sicht, danach auch im Blickfeld");
        }

        public int WarShooterEvery { get; }
        public float WarJoinRangePx { get; }
        public float PoliceRetrySeconds { get; }
        public float PoliceChoosySeconds { get; }
        public float TerritoryRadiusPx { get; }
        public float WarningSeconds { get; }
        public float WarningPauseSeconds { get; }
        public int TollCredits { get; }
        public int TollCreditsPerFloor { get; }
        public float WarChance { get; }
        public float WarMaxSeconds { get; }
        public float WarDamageFactor { get; }
        public float WarHealthFactor { get; }
        public int WarRewardCredits { get; }
        public int WarRewardCreditsPerFloor { get; }
        public int FightersPerSide { get; }
        public float WarningLeaveExtraPx { get; }
        public float TalkPauseSeconds { get; }
        public float HintDistancePx { get; }
        public float AttackNoticePx { get; }
        public int TreasuryCredits { get; }
        public int TreasuryCreditsPerFloor { get; }
        public int SecondFighterFromFloor { get; }
        public int ThirdFighterFromFloor { get; }
        public int CorpRivalFromFloor { get; }
        public int CorpHeavyFromFloor { get; }
        public float OrderedWarSeconds { get; }
        public float WarDistanceMinPx { get; }
        public float WarDistanceMaxPx { get; }
        public float WarDecidedSeconds { get; }
        public float WarBarkSeconds { get; }
        public float WarUnseenPx { get; }
        public float WarUnseenDelaySeconds { get; }
        public float WarUnseenFallSeconds { get; }
        public int WarChestCredits { get; }
        public int WarChestCreditsPerFloor { get; }
        public int PoliceCount { get; }
        public float PoliceStaySeconds { get; }
        public float PoliceLeaveSeconds { get; }
        public float PoliceStreetPx { get; }
        public int PoliceOnFootMax { get; }
        public float PoliceArrivalMaxSeconds { get; }
        public int WarFallenCreditsMin { get; }
        public int WarFallenCreditsMax { get; }
        public float WarFleeBarkChance { get; }
    }
}
