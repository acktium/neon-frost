using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält alle Balancewerte ohne eigenen Gegenstand, je Datei in tuning/ eine typisierte Klasse.</summary>
    public sealed class TuningSet
    {
        /// <param name="open">Öffnet tuning/&lt;thema&gt;.json; null, wenn die Datei fehlt oder unlesbar ist (dann schon gemeldet).</param>
        internal TuningSet(Func<string, FieldReader> open)
        {
            Alarm = Read(open, "alarm", r => new AlarmTuning(r));
            Assist = Read(open, "assist", r => new AssistTuning(r));
            Audio = Read(open, "audio", r => new AudioTuning(r));
            Behavior = Read(open, "behavior", r => new BehaviorTuning(r));
            Calm = Read(open, "calm", r => new CalmTuning(r));
            Camera = Read(open, "camera", r => new CameraTuning(r));
            Campfire = Read(open, "campfire", r => new CampfireTuning(r));
            City = Read(open, "city", r => new CityTuning(r));
            Combat = Read(open, "combat", r => new CombatTuning(r));
            Doors = Read(open, "doors", r => new DoorTuning(r));
            Economy = Read(open, "economy", r => new EconomyTuning(r));
            Endings = Read(open, "endings", r => new EndingTuning(r));
            Enemies = Read(open, "enemies", r => new EnemyTuning(r));
            Entrances = Read(open, "entrances", r => new EntranceTuning(r));
            Feedback = Read(open, "feedback", r => new FeedbackTuning(r));
            Gangs = Read(open, "gangs", r => new GangTuning(r));
            Hideout = Read(open, "hideout", r => new HideoutTuning(r));
            Hud = Read(open, "hud", r => new HudTuning(r));
            Input = Read(open, "input", r => new InputTuning(r));
            Interaction = Read(open, "interaction", r => new InteractionTuning(r));
            Lamps = Read(open, "lamps", r => new LampTuning(r));
            Loot = Read(open, "loot", r => new LootTuning(r));
            Player = Read(open, "player", r => new PlayerTuning(r));
            Psycho = Read(open, "psycho", r => new PsychoTuning(r));
            Revive = Read(open, "revive", r => new ReviveTuning(r));
            Run = Read(open, "run", r => new RunTuning(r));
            Split = Read(open, "split", r => new SplitTuning(r));
            Stealth = Read(open, "stealth", r => new StealthTuning(r));
            Terminal = Read(open, "terminal", r => new TerminalTuning(r));
            Tiles = Read(open, "tiles", r => new TileTuning(r));
            Wanted = Read(open, "wanted", r => new WantedTuning(r));
            Weather = Read(open, "weather", r => new WeatherTuning(r));
            Menu = Read(open, "menu", r => new MenuTuning(r));
            Outbreak = Read(open, "outbreak", r => new OutbreakTuning(r));
            Scene = Read(open, "scene", r => new SceneTuning(r));
        }

        public AlarmTuning Alarm { get; }
        public AssistTuning Assist { get; }
        public AudioTuning Audio { get; }
        public BehaviorTuning Behavior { get; }
        public CalmTuning Calm { get; }
        public CameraTuning Camera { get; }
        public CampfireTuning Campfire { get; }
        public CityTuning City { get; }
        public CombatTuning Combat { get; }
        public DoorTuning Doors { get; }
        public EconomyTuning Economy { get; }
        public EndingTuning Endings { get; }
        public EnemyTuning Enemies { get; }
        public EntranceTuning Entrances { get; }
        public FeedbackTuning Feedback { get; }
        public GangTuning Gangs { get; }
        public HideoutTuning Hideout { get; }
        public HudTuning Hud { get; }
        public InputTuning Input { get; }
        public InteractionTuning Interaction { get; }
        public LampTuning Lamps { get; }
        public LootTuning Loot { get; }
        public PlayerTuning Player { get; }
        public PsychoTuning Psycho { get; }
        public ReviveTuning Revive { get; }
        public RunTuning Run { get; }
        public SplitTuning Split { get; }
        public StealthTuning Stealth { get; }
        public TerminalTuning Terminal { get; }
        public TileTuning Tiles { get; }
        public WantedTuning Wanted { get; }
        public WeatherTuning Weather { get; }
        public MenuTuning Menu { get; }
        public OutbreakTuning Outbreak { get; }
        public SceneTuning Scene { get; }

        /// <summary>Alle Themen; für jedes muss es genau eine Datei geben.</summary>
        internal static IReadOnlyList<string> Themes { get; } = new[]
        {
            "alarm",
            "assist",
            "audio",
            "behavior",
            "calm",
            "camera",
            "campfire",
            "city",
            "combat",
            "doors",
            "economy",
            "endings",
            "enemies",
            "entrances",
            "feedback",
            "gangs",
            "hideout",
            "hud",
            "input",
            "interaction",
            "lamps",
            "loot",
            "menu",
            "player",
            "psycho",
            "revive",
            "run",
            "split",
            "stealth",
            "terminal",
            "tiles",
            "wanted",
            "weather",
            "outbreak",
            "scene"
        };

        private static T Read<T>(Func<string, FieldReader> open, string theme, Func<FieldReader, T> create) where T : class
        {
            FieldReader reader = open(theme);
            return reader == null ? null : create(reader);
        }
    }
}
