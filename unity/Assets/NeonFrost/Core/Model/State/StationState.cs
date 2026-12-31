using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält eine Station der Ebene: Laden, Bar, Doc, Waffenhändler, Automat. Entsteht aus LevelDef.Stations.</summary>
    public sealed class Station
    {
        internal readonly List<int> OfferList = new List<int>();

        internal Station(int id, LevelStation level)
        {
            Id = id;
            Level = level;
        }

        public int Id { get; }

        /// <summary>Feste Angaben: Art, Ort, Raum, Plätze für Ware.</summary>
        public LevelStation Level { get; }

        /// <summary>Kennung der Figur hinter dem Tresen; 0 ohne.</summary>
        public int NpcId { get; internal set; }

        /// <summary>Kennung des Geräts; 0 ohne.</summary>
        public int PropId { get; internal set; }

        /// <summary>Kennungen der ausliegenden Ware (Pickup mit Preis).</summary>
        public IReadOnlyList<int> Offers => OfferList;

        /// <summary>Wie oft hier schon gekauft oder benutzt wurde.</summary>
        public int UseCount { get; internal set; }

        /// <summary>Hat nichts mehr oder will nichts mehr verkaufen.</summary>
        public bool IsClosed { get; internal set; }
    }

    /// <summary>Hält eine Ware mit Preisschild. Ohne Eintrag hier kostet ein Fund nichts.</summary>
    public sealed class Ware
    {
        internal Ware(int pickupId, int stationId, int basePrice, int perFloor, bool isShopWare)
        {
            PickupId = pickupId;
            StationId = stationId;
            BasePriceCredits = basePrice;
            PerFloorCredits = perFloor;
            IsShopWare = isShopWare;
        }

        public int PickupId { get; }

        /// <summary>Station, zu der sie gehört; 0 im Laden.</summary>
        public int StationId { get; }

        public int BasePriceCredits { get; }
        public int PerFloorCredits { get; }

        /// <summary>Ladenware rechnet mit dem Viertel, Angebote der Spezialisten mit der Ebene.</summary>
        public bool IsShopWare { get; }
    }

    /// <summary>Hält alle Stationen der Ebene, ihre Ware, den Preisfaktor und den einen laufenden Vorfall.</summary>
    public sealed class StationState
    {
        internal readonly List<Station> StationList = new List<Station>();
        internal readonly List<Ware> WareList = new List<Ware>();

        public IReadOnlyList<Station> All => StationList;
        public IReadOnlyList<Ware> Wares => WareList;

        /// <summary>Preisfaktor durch gerettete oder ausgepresste Händler.</summary>
        public float PriceFactor { get; internal set; } = 1f;

        /// <summary>Faktor aus Ereignis und Sonne, mit dem die Schilder zuletzt geschrieben wurden; 0 heißt: noch nie.</summary>
        public float LabelFactor { get; internal set; }

        public IncidentState Incident { get; } = new IncidentState();
    }
}
