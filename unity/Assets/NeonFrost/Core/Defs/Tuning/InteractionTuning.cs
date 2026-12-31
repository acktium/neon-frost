using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält die Reichweiten von Interagieren; Haltezeiten stehen am Prop oder in tuning/doors.
    /// Datei: tuning/interaction.json.
    /// </summary>
    public sealed class InteractionTuning
    {
        internal InteractionTuning(FieldReader r)
        {
            PickupRangePx = r.Float("pickupRangePx", 10f, 200f, "Reichweite zu Funden und Waren");
            PropRangePx = r.Float("propRangePx", 10f, 200f, "Reichweite bis zur Kante eines Props");
            ObjectiveRangePx = r.Float("objectiveRangePx", 10f, 200f, "Reichweite bis zur Kante eines Dings, das ein Auftrag verlangt");
            PersonRangePx = r.Float("personRangePx", 10f, 200f, "Reichweite zu Personen");
            DoorRangePx = r.Float("doorRangePx", 10f, 200f, "Reichweite zu Türen");
            TouchRangePx = r.Float("touchRangePx", 0f, 60f,
                "so nah an Gerät, Person oder Schloss gilt die Aktionstaste ihnen und nicht einer Waffe am Boden");
            HoboPriceCredits = r.Int("hoboPriceCredits", 0, 500, "Spende an einen Obdachlosen");
            HoboHealth = r.Float("hoboHealth", 0f, 200f, "Leben, das er dafür teilt");
            ElevatorHintPauseSeconds = r.Float("elevatorHintPauseSeconds", 0f, 60f,
                "Pause zwischen zwei Hinweisen auf den liegenden Bruder");
        }

        public float ElevatorHintPauseSeconds { get; }
        public float PickupRangePx { get; }
        public float PropRangePx { get; }
        public float ObjectiveRangePx { get; }
        public float PersonRangePx { get; }
        public float DoorRangePx { get; }
        public float TouchRangePx { get; }
        public int HoboPriceCredits { get; }
        public float HoboHealth { get; }
    }
}
