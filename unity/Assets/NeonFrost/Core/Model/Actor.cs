using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Gemeinsamer Teil aller Figuren: Brüder, Gegner, Passanten, Bosse. Ort ist der Fußpunkt in Weltpixeln.
    /// Pos ändert nur MotionService, Health und Shield nur DamageService und HealService.
    /// </summary>
    public abstract class Actor
    {
        private protected Actor(int id)
        {
            Id = id;
        }

        /// <summary>Kennung, auf dieser Ebene einmalig über alle Dinge hinweg; 0 heißt überall "niemand".</summary>
        public int Id { get; }

        /// <summary>Fußpunkt in Weltpixeln.</summary>
        public Vec2 Pos { get; internal set; }

        /// <summary>Ort vor diesem Schritt; die Darstellung blendet zwischen beiden. Ein Teleport setzt beide gleich.</summary>
        public Vec2 PrevPos { get; internal set; }

        /// <summary>Eigene Laufgeschwindigkeit in Pixel je Sekunde, ohne Rückstoß.</summary>
        public Vec2 Velocity { get; internal set; }

        /// <summary>Rückstoß in Pixel je Sekunde; kommt zur Laufgeschwindigkeit dazu und klingt ab.</summary>
        public Vec2 Knockback { get; internal set; }

        /// <summary>Blick- und Zielrichtung, Länge 1.</summary>
        public Vec2 Facing { get; internal set; } = Vec2.Down;

        /// <summary>Körperradius in Pixeln für Treffer. Für die Bewegung gilt er mal collisionRadiusFactor.</summary>
        public float Radius { get; internal set; }

        public float Health { get; internal set; }
        public float MaxHealth { get; internal set; }

        /// <summary>Schildpunkte; sie gehen vor dem Leben verloren.</summary>
        public float Shield { get; internal set; }

        /// <summary>Höchster Schild, bis zu dem er von selbst nachlädt; 0 ohne Schildgenerator.</summary>
        public float MaxShield { get; internal set; }

        public BodyKind Body { get; internal set; }
        public Faction Faction { get; internal set; }

        /// <summary>Schwebt über Props, aber nicht über Wände.</summary>
        public bool IsFlying { get; internal set; }

        /// <summary>Sekunden, in denen kein Schaden ankommt. Immer als Maximum setzen, nie addieren.</summary>
        public float InvulnerableLeft { get; internal set; }

        /// <summary>Sekunden seit dem letzten durchgekommenen Treffer; wächst weiter, solange nichts geschieht.</summary>
        public float SecondsSinceHurt { get; internal set; } = float.MaxValue;

        /// <summary>Wie SecondsSinceHurt, aber nur für einzelne Treffer: Feuer und andere Dauerwirkungen zählen nicht.</summary>
        public float SecondsSinceStruck { get; internal set; } = float.MaxValue;

        /// <summary>Schaden dieses letzten einzelnen Treffers, an Schild und Leben zusammen.</summary>
        public float LastStrikeDamage { get; internal set; }

        /// <summary>Wahr: wird im CleanupSystem entfernt und zählt ab sofort nicht mehr.</summary>
        public bool Removed { get; internal set; }

        public StatusState Status { get; } = new StatusState();

        /// <summary>Dauerwirkungen aus Klasse, Implantaten oder Affixen.</summary>
        public PassiveSet Passives { get; } = new PassiveSet();

        /// <summary>Lebensanteil 0 bis 1.</summary>
        public float HealthFraction => MaxHealth > 0f ? Health / MaxHealth : 0f;

        /// <summary>Wahr, solange die Figur steht: lebt, ist nicht entfernt und liegt nicht am Boden.</summary>
        public bool IsStanding => !Removed && Health > 0f;
    }

    /// <summary>Beschreibt einen der beiden Brüder auf dieser Ebene.</summary>
    public sealed class Player : Actor
    {
        internal Player(int id, BrotherId brother, ClassDef classDef) : base(id)
        {
            Brother = brother;
            Class = classDef;
        }

        public BrotherId Brother { get; }
        public ClassDef Class { get; }

        /// <summary>Nur PlayerModes.Enter ändert den Modus.</summary>
        public PlayerMode Mode { get; internal set; }

        /// <summary>Restzeit des Modus in Sekunden; bei Free, Channeling und Downed ohne Bedeutung.</summary>
        public float ModeLeft { get; internal set; }

        /// <summary>Sekunden seit dem Wechsel in diesen Modus.</summary>
        public float ModeSeconds { get; internal set; }

        public PlayerInputState Input { get; } = new PlayerInputState();
        public PlayerMotionState Motion { get; } = new PlayerMotionState();
        public WeaponState Weapons { get; } = new WeaponState();
        public AbilityState Ability { get; } = new AbilityState();
        public InventoryState Inventory { get; } = new InventoryState();
        public ModState Mods { get; } = new ModState();
        public ReviveState Revive { get; } = new ReviveState();
        public InteractionState Interaction { get; } = new InteractionState();

        public HideoutState Hideout { get; } = new HideoutState();

        public bool IsDowned => Mode == PlayerMode.Downed;

        /// <summary>Steckt in einem Versteck: Niemand sieht ihn, und er kann nur aussteigen.</summary>
        public bool IsHidden => Mode == PlayerMode.Hidden;
    }

    /// <summary>Beschreibt eine Figur, die kein Bruder ist: Gegner, Boss, Passant, Händler, Geisel, Verbündeter.</summary>
    public sealed class Npc : Actor
    {
        internal readonly List<string> AffixList = new List<string>();

        internal Npc(int id, string kind) : base(id)
        {
            Kind = kind;
        }

        /// <summary>Kennung in enemies oder bosses.</summary>
        public string Kind { get; }

        /// <summary>null bei einem Boss.</summary>
        public EnemyDef Enemy { get; internal set; }

        /// <summary>null bei allen anderen.</summary>
        public BossDef Boss { get; internal set; }

        public bool IsBoss => Boss != null;
        public string Name { get; internal set; } = "";

        /// <summary>Figurensatz in sprites.json, beim Erzeugen gewählt.</summary>
        public string Character { get; internal set; } = "";

        /// <summary>Unveränderliche Aufstellung aus dem Level oder von einer Verstärkung; siehe NpcOrigin.</summary>
        public NpcOrigin Origin { get; internal set; }

        /// <summary>Elite-Implantate; leer bei gewöhnlichen Figuren.</summary>
        public IReadOnlyList<string> Affixes => AffixList;

        public bool IsElite => AffixList.Count > 0;

        /// <summary>Grundtempo in Pixel je Sekunde, schon mit dem Waffenfaktor aus tuning/enemies.</summary>
        public float SpeedPxPerSecond { get; internal set; }

        /// <summary>Faktor auf den Waffenschaden: Art × Ebene × Implantate der Brüder.</summary>
        public float DamageFactor { get; internal set; } = 1f;

        /// <summary>Sichtweite in Pixeln ohne Wetter und Schleichen.</summary>
        public float SightPx { get; internal set; }

        /// <summary>Restzeit als Verbündeter der Brüder in Sekunden; 0 heißt: kein Verbündeter, unendlich heißt: dauerhaft.</summary>
        public float AllyLeft { get; internal set; }

        /// <summary>Bruder, dem ein Verbündeter folgt; ohne Bedeutung, solange IsAlly falsch ist.</summary>
        public BrotherId AllyOf { get; internal set; }

        public bool IsAlly => AllyLeft > 0f;

        /// <summary>Kennung dessen, der den tödlichen Treffer gesetzt hat; 0 bei Umwelt oder solange die Figur lebt.</summary>
        public int KilledBy { get; internal set; }

        /// <summary>Waffe des tödlichen Treffers (Kennung aus weapons); leer ohne Waffe oder solange die Figur lebt.</summary>
        public string KilledWith { get; internal set; } = "";

        public NpcBrainState Brain { get; } = new NpcBrainState();

        /// <summary>Ablauf des Bosskampfs; null bei allen anderen.</summary>
        public BossState BossFight { get; internal set; }
    }
}
