using System.Collections.Generic;
using NeonFrost.Core.Defs;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält die Wahl der Brüder, die Regeln berührt. Unveränderlich; geändert wird sie als Ganzes per RunCommand.</summary>
    public sealed class RunOptions
    {
        public RunOptions(bool keepTogether = false, float aimAssistFactor = 1f, float damageTakenFactor = 1f,
            bool tapsToInteract = false, float hitStopFactor = 1f, float reviveSecondsFactor = 1f, float reviveHealthFactor = 1f)
        {
            ReviveSecondsFactor = reviveSecondsFactor;
            ReviveHealthFactor = reviveHealthFactor;
            TapsToInteract = tapsToInteract;
            HitStopFactor = hitStopFactor;
            KeepTogether = keepTogether;
            AimAssistFactor = aimAssistFactor;
            DamageTakenFactor = damageTakenFactor;
        }

        /// <summary>Bildmodus "Nie geteilt": Die Brüder können sich nicht weiter als ein Bild voneinander entfernen.</summary>
        public bool KeepTogether { get; }

        /// <summary>Faktor auf die Kegel der Zielhilfe; 0 schaltet sie wirklich aus.</summary>
        public float AimAssistFactor { get; }

        /// <summary>Unterstützungsstufe: Faktor auf Schaden von Gegnern und Umwelt an den Brüdern; 1 ist normal.</summary>
        public float DamageTakenFactor { get; }

        /// <summary>Hilfestufe: Faktor auf die Dauer des Aufhelfens; 1 ist normal.</summary>
        public float ReviveSecondsFactor { get; }

        /// <summary>Hilfestufe: Faktor auf das Leben nach dem Aufhelfen; 1 ist normal.</summary>
        public float ReviveHealthFactor { get; }

        /// <summary>Antippen statt Halten: Ein Druck beginnt eine lange Handlung, der zweite bricht sie ab.</summary>
        public bool TapsToInteract { get; }

        /// <summary>Faktor auf die Dauer jedes Trefferstopps; 0 schaltet ihn wirklich aus.</summary>
        public float HitStopFactor { get; }
    }

    /// <summary>Hält eine Schusswaffe im Gepäck.</summary>
    public sealed class LoadoutGun
    {
        internal LoadoutGun(string weapon, int magazine, int reserve)
        {
            Weapon = weapon;
            Magazine = magazine;
            Reserve = reserve;
        }

        /// <summary>Kennung aus weapons.</summary>
        public string Weapon { get; }

        public int Magazine { get; }
        public int Reserve { get; }
    }

    /// <summary>
    /// Hält, was ein Bruder von Ebene zu Ebene mitnimmt. LoadoutService schreibt es am Ebenenende und liest es am Anfang;
    /// während der Ebene gilt allein Player.
    /// </summary>
    public sealed class BrotherLoadout
    {
        internal readonly List<LoadoutGun> GunList = new List<LoadoutGun>();
        internal readonly List<ItemStack> ItemList = new List<ItemStack>();
        internal readonly List<string> ModList = new List<string>();

        internal BrotherLoadout(BrotherId brother, string classId)
        {
            Brother = brother;
            Class = classId;
        }

        public BrotherId Brother { get; }

        /// <summary>Kennung aus classes.</summary>
        public string Class { get; }

        public float Health { get; internal set; }
        public float Shield { get; internal set; }
        public IReadOnlyList<LoadoutGun> Guns => GunList;
        public int ActiveGun { get; internal set; }

        /// <summary>Kennung aus weapons.</summary>
        public string Melee { get; internal set; } = "";

        public IReadOnlyList<ItemStack> Items => ItemList;
        public int SelectedItem { get; internal set; }

        /// <summary>Gewählter Hack; nur beim Netzläufer von Bedeutung.</summary>
        public HackProgram HackProgram { get; internal set; }

        /// <summary>Kennungen aus mods.</summary>
        public IReadOnlyList<string> Mods => ModList;

        public int CollectedCredits { get; internal set; }
    }

    /// <summary>Zählt, was im ganzen Lauf geschah; nur für Anzeige und Auswertung.</summary>
    public sealed class RunStatistics
    {
        /// <summary>Gespielte Sekunden, ohne Pause und Rast.</summary>
        public float PlaySeconds { get; internal set; }

        public int Kills { get; internal set; }
        public int Downs { get; internal set; }
        public int Revives { get; internal set; }
        public int EarnedCredits { get; internal set; }
        public int ObjectivesDone { get; internal set; }
        public int FloorsDone { get; internal set; }

        /// <summary>Gefallene Cyberpsychos.</summary>
        public int Psychos { get; internal set; }

        /// <summary>Verbrauchte Klon-Chips.</summary>
        public int ChipsUsed { get; internal set; }

        public int SpentCredits { get; internal set; }

        /// <summary>Neu eingebaute Implantate beider Brüder.</summary>
        public int Implants { get; internal set; }

        /// <summary>Gelaufener Weg beider Brüder in Pixeln.</summary>
        public float DistancePx { get; internal set; }

        /// <summary>Betretene Geheimräume, je Ebene und Etage höchstens einer.</summary>
        public int SecretRooms { get; internal set; }

        /// <summary>Leben, das die Brüder anderen genommen haben, ohne Schild.</summary>
        public float DamageDealt { get; internal set; }

        /// <summary>Leben, das die Brüder verloren haben, ohne Schild.</summary>
        public float DamageTaken { get; internal set; }

        internal readonly List<StatisticCount> BossKillList = new List<StatisticCount>();
        internal readonly List<StatisticCount> WeaponKillList = new List<StatisticCount>();

        /// <summary>Besiegte Bosse nach Kennung aus bosses.</summary>
        public IReadOnlyList<StatisticCount> BossKills => BossKillList;

        /// <summary>Ausgeschaltete ohne Unbeteiligte, nach Kennung aus weapons.</summary>
        public IReadOnlyList<StatisticCount> WeaponKills => WeaponKillList;
    }

    /// <summary>Hält Ebene und Etage, deren Geheimraum schon gezählt ist.</summary>
    public readonly struct SecretPlace
    {
        internal SecretPlace(int floor, int stage)
        {
            Floor = floor;
            Stage = stage;
        }

        public int Floor { get; }
        public int Stage { get; }
    }

    /// <summary>
    /// Hält alles, was einen Lauf lang gilt. Genau das wird gespeichert (SaveCodec); wer ein Feld ergänzt, ergänzt es dort mit.
    /// </summary>
    public sealed class RunState
    {
        public const int BrotherCount = 2;

        internal readonly List<SecretPlace> SecretPlaceList = new List<SecretPlace>();

        private readonly BrotherLoadout[] loadouts = new BrotherLoadout[BrotherCount];

        internal RunState(ulong seed, RunOptions options)
        {
            Seed = seed;
            Options = options;
        }

        /// <summary>Startzahl des ganzen Laufs.</summary>
        public ulong Seed { get; }

        /// <summary>Wahl der Brüder; Teil der Einstellungen, nicht des Spielstands.</summary>
        public RunOptions Options { get; internal set; }

        /// <summary>Ebene ab 1.</summary>
        public int Floor { get; internal set; } = 1;

        /// <summary>Etage ab 1; nur Ebenen mit Etagen (End Tower) zählen weiter.</summary>
        public int Stage { get; internal set; } = 1;

        /// <summary>Kennung der Karte dieser Ebene; leer, solange keine gewählt ist.</summary>
        public string Level { get; internal set; } = "";

        /// <summary>Gemeinsamer Geldbeutel.</summary>
        public int Credits { get; internal set; }

        /// <summary>Übrige Klon-Chips.</summary>
        public int Chips { get; internal set; }

        public int MaxChips { get; internal set; }

        /// <summary>Der eine Rückkauf je Lauf ist verbraucht.</summary>
        public bool IsChipBought { get; internal set; }

        /// <summary>Zahl der Rückfälle um eine Ebene.</summary>
        public int Setbacks { get; internal set; }

        /// <summary>Höchste geschaffte Ebene; eine wiederholte Ebene gibt kein zweites Implantat-Angebot.</summary>
        public int HighestFloorDone { get; internal set; }

        /// <summary>Stufe des Heiligabend-Modus, 0 bis run.holidayMax; steht für den ganzen Lauf fest.</summary>
        public int HolidayLevel { get; internal set; }

        /// <summary>Auf jeder Ebene ist Winter statt der Jahreszeit aus floors; steht für den ganzen Lauf fest.</summary>
        public bool IsAlwaysWinter { get; internal set; }

        /// <summary>Was sich die Stadt in diesem Lauf merkt.</summary>
        public CityMemory City { get; internal set; } = new CityMemory();

        /// <summary>Wo der Geheimraum in diesem Lauf schon gezählt wurde; zwei Besuche zählen einmal.</summary>
        public IReadOnlyList<SecretPlace> SecretPlaces => SecretPlaceList;

        /// <summary>Kennung des Endes aus tuning/endings.json; leer, solange der Lauf nicht gewonnen ist.</summary>
        public string Ending { get; internal set; } = "";

        /// <summary>Wahr, sobald der Hinweis zu verriegelten Türen in diesem Lauf schon kam; wird nicht gespeichert.</summary>
        internal bool KnowsLockedDoors { get; set; }

        public WantedState Wanted { get; } = new WantedState();
        public RunStatistics Statistics { get; } = new RunStatistics();

        /// <summary>Angebot am Lagerfeuer; gilt nur in der Phase Rest.</summary>
        public RestState Rest { get; } = new RestState();

        /// <summary>Jahreszeit, die dieser Lauf auf einer Ebene hat.</summary>
        public Season SeasonOf(FloorDef floor)
        {
            return IsAlwaysWinter ? Season.Winter : floor.Season;
        }

        /// <summary>Gepäck eines Bruders; null, wenn er nicht mitspielt.</summary>
        public BrotherLoadout LoadoutOf(BrotherId brother)
        {
            return loadouts[(int)brother];
        }

        /// <summary>Wahr, wenn nur ein Bruder mitspielt.</summary>
        public bool IsSolo => loadouts[0] == null || loadouts[1] == null;

        internal void SetLoadout(BrotherLoadout loadout)
        {
            loadouts[(int)loadout.Brother] = loadout;
        }
    }
}
