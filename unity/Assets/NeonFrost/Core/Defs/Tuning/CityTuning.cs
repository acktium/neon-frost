using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält die Werte der lebenden Stadt: wer auf der Straße Hilfe braucht oder gibt, Segen und Glücksspiel, was die Brüder
    /// zu Räumen sagen und wo sie sich wärmen. Alles davon ist friedlich (W-10).
    /// </summary>
    public sealed class CityTuning
    {
        internal CityTuning(FieldReader r)
        {
            MercenaryHealthPerFloor = r.Float("mercenaryHealthPerFloor", 0f, 500f,
                "Leben, das die Söldnerin beim Anheuern je Ebene dazubekommt");
            Santa = new CitySanta(r.Object("santa", "betrunkener Weihnachtsmann"));
            Carol = new CityCarol(r.Object("carol", "Sternsinger am Weihnachtsbaum"));
            Fire = new CityFire(r.Object("fire", "Brand auf der Straße samt Feuerwehr zu Fuß"));
            Medics = new CityMedics(r.Object("medics", "Sanitäter zu Fuß"));
            Crew = new CityCrew(r.Object("crew", "Anmarsch von Feuerwehr und Sanitätern"));
            Blessing = new CityBlessing(r.Object("blessing", "Weihnachtssegen an der Spendenbox"));
            Slot = new CitySlot(r.Object("slot", "Glücksautomat"));
            Rooms = new CityRooms(r.Object("rooms", "Kommentare der Brüder zu Räumen"));
            Quiet = new CityQuiet(r.Object("quiet", "stiller Moment an einem warmen Ort"));
        }

        public float MercenaryHealthPerFloor { get; }
        public CitySanta Santa { get; }
        public CityCarol Carol { get; }
        public CityFire Fire { get; }
        public CityMedics Medics { get; }
        public CityCrew Crew { get; }
        public CityBlessing Blessing { get; }
        public CitySlot Slot { get; }
        public CityRooms Rooms { get; }
        public CityQuiet Quiet { get; }
    }

    /// <summary>Hält, wo der betrunkene Weihnachtsmann auftaucht und was er fürs Aufhelfen gibt.</summary>
    public sealed class CitySanta
    {
        internal CitySanta(FieldReader r)
        {
            Kind = r.Key("kind", ContentKinds.Enemies, "Figur");
            Items = r.KeyList("items", ContentKinds.Items, 1, 20, "eines davon gibt er sicher");
            Credits = r.Int("credits", 0, 1000, "Credits dazu");
            CreditsPerFloor = r.Int("creditsPerFloor", 0, 200, "weitere Credits je Ebene");
            DistanceMinPx = r.Float("distanceMinPx", 0f, 3000f, "mindestens so weit weg von jedem Bruder");
            DistanceMaxPx = r.Float("distanceMaxPx", 100f, 4000f, "höchstens so weit weg von einem Bruder");
        }

        public string Kind { get; }
        public IReadOnlyList<string> Items { get; }
        public int Credits { get; }
        public int CreditsPerFloor { get; }
        public float DistanceMinPx { get; }
        public float DistanceMaxPx { get; }
    }

    /// <summary>Hält Zahl, Dauer und Spende der Sternsinger.</summary>
    public sealed class CityCarol
    {
        internal CityCarol(FieldReader r)
        {
            Singer = r.Key("singer", ContentKinds.Enemies, "Figur");
            Singers = r.Int("singers", 1, 6, "so viele singen");
            Seconds = r.Float("seconds", 5f, 300f, "so lange singen sie, wenn ein Bruder in der Nähe ist");
            SongSeconds = r.Float("songSeconds", 1f, 60f, "Abstand zwischen zwei Liedzeilen");
            Health = r.Float("health", 1f, 500f, "Leben je Spende für jeden, der steht");
            PriceCredits = r.Int("priceCredits", 1, 500, "Spende in Credits");
            DistanceMinPx = r.Float("distanceMinPx", 0f, 3000f, "so weit weg vom Baum müssen beide Brüder sein, wenn sie auftauchen");
            DistanceMaxPx = r.Float("distanceMaxPx", 100f, 6000f, "weiter weg vom Baum lohnt es nicht");
            HearRangePx = r.Float("hearRangePx", 50f, 3000f, "so nah läuft ihre Zeit, und so nah singen sie");
        }

        public string Singer { get; }
        public int Singers { get; }
        public float Seconds { get; }
        public float SongSeconds { get; }
        public float Health { get; }
        public int PriceCredits { get; }
        public float DistanceMinPx { get; }
        public float DistanceMaxPx { get; }
        public float HearRangePx { get; }
    }

    /// <summary>Hält Größe und Dauer eines Brandes und die Arbeit der Feuerwehr.</summary>
    public sealed class CityFire
    {
        internal CityFire(FieldReader r)
        {
            Props = r.KeyList("props", ContentKinds.Props, 1, 20, "was im Freien brennen kann");
            DistanceMinPx = r.Float("distanceMinPx", 0f, 3000f, "mindestens so weit weg von jedem Bruder");
            DistanceMaxPx = r.Float("distanceMaxPx", 100f, 4000f, "höchstens so weit weg vom nächsten Bruder");
            RadiusPx = r.Float("radiusPx", 20f, 400f, "Radius zu Beginn");
            SmallestRadiusPx = r.Float("smallestRadiusPx", 5f, 200f, "kleiner wird es erst, wenn es aus ist");
            ClearancePx = r.Float("clearancePx", 0f, 500f, "so weit um das Feuer darf niemand stehen, wenn es ausbricht");
            Seconds = r.Float("seconds", 5f, 300f, "längste Dauer");
            LonelySeconds = r.Float("lonelySeconds", 5f, 300f, "längste Dauer, wenn keine Feuerwehr durchkommt");
            Fireman = r.Key("fireman", ContentKinds.Enemies, "Figur");
            Crew = r.Int("crew", 1, 6, "so viele kommen");
            AlarmSeconds = r.Float("alarmSeconds", 0f, 100f, "so lange nach dem Ausbruch kommen sie");
            RetrySeconds = r.Float("retrySeconds", 0.5f, 60f, "neuer Versuch, wenn sie gerade nicht durchkommen");
            StandPx = r.Float("standPx", 30f, 500f, "so weit vom Feuer stellen sie sich auf");
            SprayRangePx = r.Float("sprayRangePx", 50f, 600f, "so weit reicht ihr Strahl");
            SpraySeconds = r.Float("spraySeconds", 0.5f, 60f, "so lange löschen alle zusammen, bis es aus ist");
            ShrinkPxPerSecond = r.Float("shrinkPxPerSecond", 0f, 200f, "so viel Radius nimmt es beim Löschen ab");
        }

        public IReadOnlyList<string> Props { get; }
        public float DistanceMinPx { get; }
        public float DistanceMaxPx { get; }
        public float RadiusPx { get; }
        public float SmallestRadiusPx { get; }
        public float ClearancePx { get; }
        public float Seconds { get; }
        public float LonelySeconds { get; }
        public string Fireman { get; }
        public int Crew { get; }
        public float AlarmSeconds { get; }
        public float RetrySeconds { get; }
        public float StandPx { get; }
        public float SprayRangePx { get; }
        public float SpraySeconds { get; }
        public float ShrinkPxPerSecond { get; }
    }

    /// <summary>Hält, was die Sanitäter für Gefallene und Verletzte in ihrer Nähe tun.</summary>
    public sealed class CityMedics
    {
        internal CityMedics(FieldReader r)
        {
            Medic = r.Key("medic", ContentKinds.Enemies, "Figur");
            Crew = r.Int("crew", 1, 6, "so viele kommen");
            DistanceMaxPx = r.Float("distanceMaxPx", 100f, 6000f, "so weit weg darf der Gefallene von den Brüdern liegen");
            StandPx = r.Float("standPx", 10f, 300f, "so nah stellen sie sich zu ihm");
            Seconds = r.Float("seconds", 5f, 300f, "längste Dauer des Einsatzes");
            TreatSeconds = r.Float("treatSeconds", 0.1f, 60f, "so lange arbeiten sie dort");
            ReviveRangePx = r.Float("reviveRangePx", 10f, 1000f, "so nah muss ein liegender Bruder sein, damit sie ihm aufhelfen");
            ReviveHealthFraction = r.Float("reviveHealthFraction", 0.01f, 1f, "Anteil seines Lebens danach");
            ReviveInvulnerableSeconds = r.Float("reviveInvulnerableSeconds", 0f, 10f, "Schutzzeit danach");
            HealRangePx = r.Float("healRangePx", 10f, 1000f, "so weit um sich heilen sie Passanten");
        }

        public string Medic { get; }
        public int Crew { get; }
        public float DistanceMaxPx { get; }
        public float StandPx { get; }
        public float Seconds { get; }
        public float TreatSeconds { get; }
        public float ReviveRangePx { get; }
        public float ReviveHealthFraction { get; }
        public float ReviveInvulnerableSeconds { get; }
        public float HealRangePx { get; }
    }

    /// <summary>Hält, von wo Helfer zu Fuß dazukommen.</summary>
    public sealed class CityCrew
    {
        internal CityCrew(FieldReader r)
        {
            EntryMinPx = r.Float("entryMinPx", 0f, 3000f, "mindestens so weit vom Ziel tauchen sie auf");
            EntryMaxPx = r.Float("entryMaxPx", 100f, 4000f, "höchstens so weit vom Ziel tauchen sie auf");
            BrotherMinPx = r.Float("brotherMinPx", 0f, 3000f, "mindestens so weit von jedem Bruder tauchen sie auf");
            ArrivedPx = r.Float("arrivedPx", 30f, 200f, "so nah an seinem Platz gilt ein Helfer als angekommen");
        }

        public float EntryMinPx { get; }
        public float EntryMaxPx { get; }
        public float BrotherMinPx { get; }
        public float ArrivedPx { get; }
    }

    /// <summary>Hält Preis und Wirkung des Weihnachtssegens.</summary>
    public sealed class CityBlessing
    {
        internal CityBlessing(FieldReader r)
        {
            PriceCredits = r.Int("priceCredits", 1, 2000, "Spende in Credits");
            PricePerFloor = r.Int("pricePerFloor", 0, 500, "weitere Credits je Ebene");
            HoldSeconds = r.Float("holdSeconds", 0.2f, 5f, "Haltezeit, damit ihn niemand beim Beschenken aus Versehen kauft");
            HealthFraction = r.Float("healthFraction", 0.01f, 1f, "Anteil des Lebens, mit dem der Gefallene aufsteht");
            InvulnerableSeconds = r.Float("invulnerableSeconds", 0f, 10f, "Schutzzeit danach");
        }

        public int PriceCredits { get; }
        public int PricePerFloor { get; }
        public float HoldSeconds { get; }
        public float HealthFraction { get; }
        public float InvulnerableSeconds { get; }
    }

    /// <summary>Hält Einsatz und offene Quoten des Glücksautomaten; was an 1 fehlt, ist eine Niete.</summary>
    public sealed class CitySlot
    {
        internal CitySlot(FieldReader r)
        {
            Prop = r.Key("prop", ContentKinds.Props, "Ding, das in Clubs und Bars dazukommt");
            PriceCredits = r.Int("priceCredits", 1, 500, "Einsatz in Credits");
            Plays = r.Int("plays", 1, 100, "so viele Spiele je Ebene");
            BackChance = r.Float("backChance", 0f, 1f, "Anteil der Spiele mit dem Einsatz zurück");
            DoubleChance = r.Float("doubleChance", 0f, 1f, "Anteil der Spiele mit dem kleinen Gewinn");
            QuadChance = r.Float("quadChance", 0f, 1f, "Anteil der Spiele mit dem großen Gewinn");
            JackpotChance = r.Float("jackpotChance", 0f, 1f, "Anteil der Spiele mit dem Jackpot");
            DoubleFactor = r.Int("doubleFactor", 1, 100, "kleiner Gewinn als Vielfaches des Einsatzes");
            QuadFactor = r.Int("quadFactor", 1, 100, "großer Gewinn als Vielfaches des Einsatzes");
            JackpotFactor = r.Int("jackpotFactor", 1, 1000, "Jackpot als Vielfaches des Einsatzes");
        }

        public string Prop { get; }
        public int PriceCredits { get; }
        public int Plays { get; }
        public float BackChance { get; }
        public float DoubleChance { get; }
        public float QuadChance { get; }
        public float JackpotChance { get; }
        public int DoubleFactor { get; }
        public int QuadFactor { get; }
        public int JackpotFactor { get; }
    }

    /// <summary>Hält den Takt, in dem die Brüder über Räume reden.</summary>
    public sealed class CityRooms
    {
        internal CityRooms(FieldReader r)
        {
            FirstSeconds = r.Float("firstSeconds", 0f, 300f, "früher sagt auf einer Ebene keiner etwas");
            QuietSeconds = r.Float("quietSeconds", 0f, 300f, "so lange muss es vorher ruhig gewesen sein");
            AnswerSeconds = r.Float("answerSeconds", 0.5f, 30f, "so lange nach der ersten Zeile kommt die Antwort");
            LineSeconds = r.Float("lineSeconds", 0.5f, 30f, "so lange steht eine Zeile");
            PauseSeconds = r.Float("pauseSeconds", 0f, 600f, "Pause bis zum nächsten Kommentar");
        }

        public float FirstSeconds { get; }
        public float QuietSeconds { get; }
        public float AnswerSeconds { get; }
        public float LineSeconds { get; }
        public float PauseSeconds { get; }
    }

    /// <summary>Hält, wie sich die Brüder an einem warmen Ort erholen.</summary>
    public sealed class CityQuiet
    {
        internal CityQuiet(FieldReader r)
        {
            Prop = r.Key("prop", ContentKinds.Props, "Ding, an dem man sich wärmt");
            RangePx = r.Float("rangePx", 20f, 1000f, "so nah müssen alle Brüder daran stehen");
            Seconds = r.Float("seconds", 0.5f, 60f, "so lange müssen sie dort bleiben");
            HealthFraction = r.Float("healthFraction", 0.01f, 1f, "Anteil des höchsten Lebens, den jeder zurückbekommt");
        }

        public string Prop { get; }
        public float RangePx { get; }
        public float Seconds { get; }
        public float HealthFraction { get; }
    }
}
