using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>Nennt, was Interagieren an einem Prop bewirkt.</summary>
    public enum PropInteractionKind
    {
        LightSwitch,
        Vending,
        Atm,
        Terminal,
        Mainframe,
        Safe,
        Hideout,
        ChristmasTree,
        Elevator,
        CellBarrier,
        ShopDisplay,
        Gift,

        /// <summary>Glücksautomat; Einsatz und Quoten stehen in tuning/city.</summary>
        Slot
    }

    /// <summary>Hält die Werte einer Interaktion; welche Felder gelten, hängt von der Art ab.</summary>
    public sealed class PropInteractionDef
    {
        internal PropInteractionDef(FieldReader r)
        {
            Kind = r.Enum<PropInteractionKind>("kind", "Art der Interaktion");
            HoldSeconds = r.FloatOr("holdSeconds", 0f, 20f, 0f, "so lange muss Interagieren gehalten werden");
            switch (Kind)
            {
                case PropInteractionKind.Vending:
                    PriceCredits = r.Int("priceCredits", 1, 500, "Preis in Credits");
                    EmptyChance = r.Float("emptyChance", 0f, 1f, "Anteil der Käufe, nach denen der Automat leer ist");
                    break;
                case PropInteractionKind.Atm:
                    CreditsMin = r.Int("credits", 0, 1000, "Beute beim Aufbrechen");
                    CreditsMax = CreditsMin;
                    HackerCredits = r.Int("hackerCredits", 0, 1000, "Beute beim Hacken");
                    IsCrime = r.Bool("isCrime", "zählt als Verbrechen");
                    break;
                case PropInteractionKind.Terminal:
                    ReadCredits(r, out int terminalMin, out int terminalMax);
                    CreditsMin = terminalMin;
                    CreditsMax = terminalMax;
                    break;
                case PropInteractionKind.Mainframe:
                    RaisesAlarm = r.Bool("raisesAlarm", "löst beim Abschluss Alarm aus");
                    break;
                case PropInteractionKind.Safe:
                    ReadCredits(r, out int safeMin, out int safeMax);
                    CreditsMin = safeMin;
                    CreditsMax = safeMax;
                    OpensAtHitDamage = r.Float("opensAtHitDamage", 1f, 500f, "springt durch einen Treffer mit so viel Schaden auf");
                    NoiseRadiusPx = r.Float("noiseRadiusPx", 0f, 2000f, "Hörweite beim Knacken");
                    break;
                case PropInteractionKind.Hideout:
                    ExitHoldSeconds = r.Float("exitHoldSeconds", 0f, 10f, "Haltezeit beim Aussteigen");
                    break;
                case PropInteractionKind.Elevator:
                    RadiusPx = r.Float("radiusPx", 10f, 300f, "beide Brüder müssen so nah stehen");
                    break;
                case PropInteractionKind.Gift:
                    RadiusPx = r.Float("radiusPx", 5f, 200f, "so nah geht es von selbst auf");
                    ReadCredits(r, out int giftMin, out int giftMax);
                    CreditsMin = giftMin;
                    CreditsMax = giftMax;
                    CreditsChance = r.Float("creditsChance", 0f, 1f, "Anteil der Geschenke mit Credits");
                    ItemChance = r.Float("itemChance", 0f, 1f, "Anteil der Geschenke mit einem Item");
                    WeaponChance = r.Float("weaponChance", 0f, 1f,
                        "Anteil der Geschenke mit einer Waffe; in allen übrigen steckt ein Implantat");
                    break;
            }
        }

        public PropInteractionKind Kind { get; }
        public float HoldSeconds { get; }
        public float ExitHoldSeconds { get; }
        public int PriceCredits { get; }
        public float EmptyChance { get; }
        public int CreditsMin { get; }
        public int CreditsMax { get; }
        public int HackerCredits { get; }
        public bool IsCrime { get; }
        public bool RaisesAlarm { get; }
        public float OpensAtHitDamage { get; }
        public float NoiseRadiusPx { get; }
        public float RadiusPx { get; }
        public float CreditsChance { get; }
        public float ItemChance { get; }
        public float WeaponChance { get; }

        private static void ReadCredits(FieldReader r, out int min, out int max)
        {
            min = r.Int("creditsMin", 0, 1000, "wenigste Credits");
            max = r.Int("creditsMax", 0, 1000, "meiste Credits");
        }
    }
}
