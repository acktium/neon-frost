using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält Takt und Maße der Vorfälle auf der Straße: höchstens einer zugleich und nur, wenn es ruhig ist (W-10).
    /// Teil von tuning/economy.json, Feld incidents.
    /// </summary>
    public sealed class IncidentTuning
    {
        internal IncidentTuning(FieldReader r)
        {
            FirstMinSeconds = r.Float("firstMinSeconds", 1f, 1000f, "frühester erster Vorfall einer Ebene");
            FirstMaxSeconds = r.Float("firstMaxSeconds", 1f, 1000f, "spätester erster Vorfall einer Ebene, wenn es ruhig ist");
            GapMinSeconds = r.Float("gapMinSeconds", 1f, 1000f, "kürzester Abstand zwischen zwei Vorfällen");
            GapMaxSeconds = r.Float("gapMaxSeconds", 1f, 1000f, "längster Abstand zwischen zwei Vorfällen");
            CalmSeconds = r.Float("calmSeconds", 0f, 300f, "so lange muss es vorher ruhig gewesen sein");
            RetrySeconds = r.Float("retrySeconds", 1f, 100f, "neuer Versuch, wenn es noch nicht ruhig ist");
            RememberedKinds = r.Int("rememberedKinds", 0, 5, "so viele letzte Arten kommen nicht gleich wieder");
            Gangster = r.Key("gangster", ContentKinds.Enemies, "Gangster bei Schutzgeld und Streit");
            Officer = r.Key("officer", ContentKinds.Enemies, "Gegenseite beim Streit");
            DeliveryItems = r.KeyList("deliveryItems", ContentKinds.Pickups, 1, 20, "mögliche Fehllieferungen");
            FightersPerSide = r.Int("fightersPerSide", 1, 6, "Figuren je Seite bei Schutzgeld und Streit");
            ShakedownSeconds = r.Float("shakedownSeconds", 5f, 300f, "so lange haben die Brüder Zeit, den Händler zu retten");
            ShakedownRangePx = r.Float("shakedownRangePx", 100f, 2000f, "nur so nah läuft die Zeit der Erpressung");
            WithdrawSeconds = r.Float("withdrawSeconds", 5f, 1000f, "nach dieser Zeit endet jeder Vorfall von selbst");
            QuarrelSeconds = r.Float("quarrelSeconds", 5f, 300f, "längste Dauer eines Streits");
            DistanceMinPx = r.Float("distanceMinPx", 0f, 3000f, "Vorfälle mit Figuren beginnen mindestens so weit weg");
            DistanceMaxPx = r.Float("distanceMaxPx", 100f, 4000f, "Vorfälle mit Figuren beginnen höchstens so weit weg");
            DeliveryMinPx = r.Float("deliveryMinPx", 0f, 1000f, "Fehllieferung mindestens so weit weg");
            DeliveryMaxPx = r.Float("deliveryMaxPx", 50f, 1000f, "Fehllieferung höchstens so weit weg");
            DeliveryWeaponChance = r.Float("deliveryWeaponChance", 0f, 1f, "Anteil der Fehllieferungen mit einer Waffe dazu");
            LeaveDistancePx = r.Float("leaveDistancePx", 100f, 3000f, "erst so weit weg verschwinden übrige Beteiligte");
            MaxActiveNpcs = r.Int("maxActiveNpcs", 1, 200, "sind mehr Figuren in der Nähe der Brüder, beginnt nichts Neues");
            NoPlaceSeconds = r.Float("noPlaceSeconds", 1f, 300f, "neuer Versuch, wenn es ruhig war, aber kein Vorfall Platz fand");
        }

        public float FirstMinSeconds { get; }
        public float FirstMaxSeconds { get; }
        public float GapMinSeconds { get; }
        public float GapMaxSeconds { get; }
        public float CalmSeconds { get; }
        public float RetrySeconds { get; }
        public int RememberedKinds { get; }
        public string Gangster { get; }
        public string Officer { get; }
        public IReadOnlyList<string> DeliveryItems { get; }
        public int FightersPerSide { get; }
        public float ShakedownSeconds { get; }
        public float ShakedownRangePx { get; }
        public float WithdrawSeconds { get; }
        public float QuarrelSeconds { get; }
        public float DistanceMinPx { get; }
        public float DistanceMaxPx { get; }
        public float DeliveryMinPx { get; }
        public float DeliveryMaxPx { get; }
        public float DeliveryWeaponChance { get; }
        public float LeaveDistancePx { get; }
        public int MaxActiveNpcs { get; }
        public float NoPlaceSeconds { get; }
    }
}
