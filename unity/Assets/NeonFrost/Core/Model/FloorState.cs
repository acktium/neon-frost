using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Beschreibt ein Geräusch, das in diesem Schritt jemand hören kann.</summary>
    public readonly struct Noise
    {
        public readonly Vec2 Pos;

        /// <summary>Hörweite in Pixeln, schon mit Wetter.</summary>
        public readonly float RadiusPx;

        /// <summary>Verursacher; 0 bei Umwelt.</summary>
        public readonly int SourceId;

        /// <summary>Laut heißt: Gegner gehen nachsehen. Leise heißt: Sie drehen nur den Kopf.</summary>
        public readonly bool IsLoud;

        /// <summary>Herkunft; nur Schüsse und Explosionen rufen Verstärkung.</summary>
        public readonly NoiseCause Cause;

        internal Noise(Vec2 pos, float radiusPx, int sourceId, bool isLoud, NoiseCause cause)
        {
            Pos = pos;
            RadiusPx = radiusPx;
            SourceId = sourceId;
            IsLoud = isLoud;
            Cause = cause;
        }
    }

    /// <summary>
    /// Hält alles, was eine Ebene lang gilt. Wird je Ebene neu gebaut (FloorBuilder) und nie zurückgesetzt.
    /// Alle Listen sind aufsteigend nach Id. Neues kommt über Spawner in die Zugangslisten, Entferntes wird nur markiert.
    /// </summary>
    public sealed class FloorState
    {
        internal readonly List<Player> PlayerList = new List<Player>();
        internal readonly List<Npc> NpcList = new List<Npc>();
        internal readonly List<Projectile> ProjectileList = new List<Projectile>();
        internal readonly List<Prop> PropList = new List<Prop>();
        internal readonly List<Door> DoorList = new List<Door>();
        internal readonly List<Pickup> PickupList = new List<Pickup>();
        internal readonly List<Zone> ZoneList = new List<Zone>();
        internal readonly List<Objective> ObjectiveList = new List<Objective>();
        internal readonly List<Noise> NoiseList = new List<Noise>();
        internal readonly List<string> NotProgrammedList = new List<string>();

        // Nummern der Geheimräume, die ein Bruder schon betreten hat; jeder zählt einmal.
        internal readonly List<int> FoundSecretList = new List<int>();

        // Zugänge dieses Schritts; CleanupSystem hängt sie am Ende an. Kennungen wachsen, also bleiben die Listen sortiert.
        internal readonly List<Npc> NewNpcs = new List<Npc>();
        internal readonly List<Projectile> NewProjectiles = new List<Projectile>();
        internal readonly List<Pickup> NewPickups = new List<Pickup>();
        internal readonly List<Zone> NewZones = new List<Zone>();

        // Zu jedem Licht der Karte sein Ding, in derselben Reihenfolge; null ohne.
        internal readonly List<Prop> LightOwners = new List<Prop>();

        private int lastId;

        internal FloorState(FloorDef def, LevelDef level, TileMap map, int stage = 1)
        {
            Def = def;
            Stage = stage;
            Level = level;
            Map = map;
        }

        public FloorDef Def { get; }

        /// <summary>Jahreszeit, die hier wirklich herrscht: Wetter, Bilder und Texte fragen alle hier.</summary>
        public Season Season { get; internal set; }

        /// <summary>Feste Karte: Räume, Gebiete, Lichter, Startpunkte.</summary>
        public LevelDef Level { get; }

        /// <summary>Nummer der Ebene ab 1.</summary>
        public int Number => Def.Number;

        /// <summary>Etage ab 1; 1 auf Ebenen ohne Etagen.</summary>
        public int Stage { get; }

        /// <summary>Boss, der hier wartet; leer auf Ebenen ohne Boss und auf den unteren Etagen.</summary>
        public string Boss => Def.BossOn(Stage);

        public TileMap Map { get; }

        /// <summary>Verstrichene Sekunden auf dieser Ebene; steht während eines Trefferstopps.</summary>
        public float Time { get; internal set; }

        /// <summary>Gezählte Schritte auf dieser Ebene; läuft immer weiter.</summary>
        public int Tick { get; internal set; }

        public FloorOutcome Outcome { get; internal set; }

        /// <summary>Mitspielende Brüder, Kai zuerst.</summary>
        public IReadOnlyList<Player> Players => PlayerList;

        public IReadOnlyList<Npc> Npcs => NpcList;
        public IReadOnlyList<Projectile> Projectiles => ProjectileList;
        public IReadOnlyList<Prop> Props => PropList;
        public IReadOnlyList<Door> Doors => DoorList;
        public IReadOnlyList<Pickup> Pickups => PickupList;
        public IReadOnlyList<Zone> Zones => ZoneList;
        public IReadOnlyList<Objective> Objectives => ObjectiveList;

        /// <summary>Geräusche, die PerceptionSystem noch nicht verarbeitet hat.</summary>
        public IReadOnlyList<Noise> Noises => NoiseList;

        /// <summary>Inhalte dieser Ebene, deren Baustein noch nicht programmiert ist; nie still, sondern hier nachzulesen.</summary>
        public IReadOnlyList<string> NotProgrammed => NotProgrammedList;

        public HitStopState HitStop { get; } = new HitStopState();
        public AlarmState Alarm { get; } = new AlarmState();
        public PoliceState Police { get; } = new PoliceState();
        public DirectorState Director { get; } = new DirectorState();
        public DefeatState Defeat { get; } = new DefeatState();
        public ElevatorState Elevator { get; } = new ElevatorState();
        public WeatherState Weather { get; } = new WeatherState();
        public StationState Stations { get; } = new StationState();
        public OutbreakState Outbreak { get; } = new OutbreakState();

        /// <summary>Der Geheimraum steht auf der kleinen Karte: Terminal, Informantin oder Obdachloser haben ihn verraten.</summary>
        public bool IsSecretKnown { get; internal set; }

        /// <summary>Ein Bruder war schon im Geheimraum.</summary>
        public bool IsSecretFound { get; internal set; }

        /// <summary>Vor dem ersten Cyberpsycho, der die Brüder sieht, wird einmal je Ebene gewarnt.</summary>
        public bool IsPsychoAnnounced { get; internal set; }

        public EntranceState Entrance { get; } = new EntranceState();
        public GangState Gangs { get; } = new GangState();
        public CityState City { get; } = new CityState();
        public TrafficState Traffic { get; } = new TrafficState();

        /// <summary>Verzeichnis der Prop-Körper je Kachel für Kollision und Sicht.</summary>
        internal World.PropGrid PropGrid { get; set; }

        /// <summary>Spielender Bruder; null, wenn er nicht mitspielt.</summary>
        public Player PlayerOf(BrotherId brother)
        {
            foreach (Player player in PlayerList)
            {
                if (player.Brother == brother)
                {
                    return player;
                }
            }

            return null;
        }

        /// <summary>Figur zu einer Kennung; null, wenn es sie nicht (mehr) gibt.</summary>
        public Actor FindActor(int id)
        {
            foreach (Player player in PlayerList)
            {
                if (player.Id == id)
                {
                    return player;
                }
            }

            return FindNpc(id);
        }

        /// <summary>Figur, die kein Bruder ist; null, wenn es sie nicht (mehr) gibt.</summary>
        public Npc FindNpc(int id)
        {
            int index = Search(NpcList, id, npc => npc.Id);
            return index >= 0 && !NpcList[index].Removed ? NpcList[index] : null;
        }

        /// <summary>Prop zu einer Kennung, auch wenn es zerstört ist; null, wenn es keines ist.</summary>
        public Prop FindProp(int id)
        {
            int index = Search(PropList, id, prop => prop.Id);
            return index >= 0 ? PropList[index] : null;
        }

        /// <summary>Fund zu einer Kennung; null, wenn er schon weg ist.</summary>
        public Pickup FindPickup(int id)
        {
            int index = Search(PickupList, id, pickup => pickup.Id);
            return index >= 0 && !PickupList[index].Removed ? PickupList[index] : null;
        }

        /// <summary>Prop zu seiner Kennung in der Leveldatei ("p12"); null, wenn es keines gibt.</summary>
        public Prop FindProp(string key)
        {
            foreach (Prop prop in PropList)
            {
                if (prop.Key == key)
                {
                    return prop;
                }
            }

            return null;
        }

        /// <summary>Raum an einem Ort; null im Freien und in Wänden.</summary>
        public LevelRoom RoomAt(Vec2 pos)
        {
            int x = Map.ToTile(pos.X);
            int y = Map.ToTile(pos.Y);
            for (int i = 0; i < Level.Rooms.Count; i++)
            {
                LevelRoom room = Level.Rooms[i];
                TileRect tiles = room.Tiles;
                if (x >= tiles.X && y >= tiles.Y && x < tiles.X + tiles.Width && y < tiles.Y + tiles.Height)
                {
                    return room;
                }
            }

            return null;
        }

        /// <summary>Liegt der Ort unter dem Dach des Turms? Dort gilt kein Wetter; Räume der Stadt zählen nicht dazu.</summary>
        public bool IsRoofed(Vec2 pos)
        {
            if (!Level.IsOutdoor)
            {
                return true;
            }

            int x = Map.ToTile(pos.X);
            int y = Map.ToTile(pos.Y);
            foreach (TileRect roof in Level.RoofedTiles)
            {
                if (x >= roof.X && y >= roof.Y && x < roof.X + roof.Width && y < roof.Y + roof.Height)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Drinnen heißt: unter dem Dach des Turms oder in einem Raum. Sicht, Klang und Wetterbild fragen alle hier.</summary>
        public bool IsInside(Vec2 pos)
        {
            return IsRoofed(pos) || RoomAt(pos) != null;
        }

        /// <summary>Nächste freie Kennung; über alle Arten von Dingen fortlaufend.</summary>
        internal int NextId()
        {
            lastId++;
            return lastId;
        }

        private static int Search<T>(List<T> sorted, int id, System.Func<T, int> idOf)
        {
            int low = 0;
            int high = sorted.Count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                int found = idOf(sorted[middle]);
                if (found == id)
                {
                    return middle;
                }

                if (found < id)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return -1;
        }
    }
}
