using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Bündelt, was Systeme, Dienste und Bausteine während einer Ebene brauchen: Lauf, Ebene, Inhalte, Zufall, Eingaben,
    /// Ereignisse. Entsteht je Ebene neu und hält selbst keinen Spielzustand.
    /// </summary>
    internal sealed class FloorContext
    {
        // Abstand der Startzahlen zweier Ebenen desselben Laufs; groß und prim, damit sich Ströme nicht überlappen.
        private const ulong SeedPerFloor = 7919UL;

        // Eine Ebene nach einem Rückfall soll nicht dieselbe sein wie vorher.
        private const ulong SeedPerSetback = 100003UL;

        // Ebenso die Etagen einer Ebene; die erste ändert nichts, damit alle übrigen Ebenen bleiben, wie sie waren.
        private const ulong SeedPerStage = 104729UL;

        public FloorContext(ContentDb content, BlockLibrary blocks, RunState run, FloorState floor, List<SimEvent> events)
        {
            Content = content;
            Blocks = blocks;
            Run = run;
            Floor = floor;
            Events = events;
            ulong seed = SeedOf(run);
            Outfit = new Rng(seed, (ulong)RngStream.Outfit);
            Loot = new Rng(seed, (ulong)RngStream.Loot);
            Combat = new Rng(seed, (ulong)RngStream.Combat);
            Ai = new Rng(seed, (ulong)RngStream.Ai);
            World = new Rng(seed, (ulong)RngStream.World);
        }

        /// <summary>Nennt die Zufallsströme. Die Zahlen dürfen sich nie ändern, sonst verschiebt sich jeder Lauf.</summary>
        private enum RngStream
        {
            Outfit = 1,
            Loot = 2,
            Combat = 3,
            Ai = 4,
            World = 5
        }

        public ContentDb Content { get; }
        public TuningSet Tuning => Content.Tuning;
        public BlockLibrary Blocks { get; }
        public RunState Run { get; }
        public FloorState Floor { get; }
        public TileMap Map => Floor.Map;

        /// <summary>Dauer dieses Schritts in Spielsekunden; während eines Trefferstopps nur ein Bruchteil von Sim.Dt.</summary>
        public float Dt => Sim.Dt * TimeFactor;

        /// <summary>Tempo der Welt in diesem Schritt; setzt nur HitStopSystem.</summary>
        public float TimeFactor { get; set; } = 1f;

        /// <summary>Eingaben dieses Schritts.</summary>
        public TickInput Input { get; set; }

        /// <summary>Was in diesem Schritt geschah; GameSession leert die Liste vor dem nächsten.</summary>
        public List<SimEvent> Events { get; }

        /// <summary>Aufbau der Ebene: Figuren, Aussehen, Implantate der Elite, Ware.</summary>
        public Rng Outfit { get; }

        /// <summary>Beute und Belohnungen.</summary>
        public Rng Loot { get; }

        /// <summary>Streuung, Krit und jede andere Kampfchance.</summary>
        public Rng Combat { get; }

        /// <summary>Entscheidungen der Figuren.</summary>
        public Rng Ai { get; }

        /// <summary>Wetter und Vorfälle.</summary>
        public Rng World { get; }

        /// <summary>Rechenblatt zum Wiederverwenden; nur innerhalb eines Aufrufs von PlayerStats gültig.</summary>
        public StatSheet Sheet { get; } = new StatSheet();

        /// <summary>Meldet ein Ereignis an Bild, Ton und Vibration.</summary>
        public void Emit(in SimEvent simEvent)
        {
            Events.Add(simEvent);
        }

        /// <summary>Zeigt den Brüdern einen Hinweis; key steht in texts, brother 0 heißt: für beide.</summary>
        public void Notice(string key, int brother = 0, int importance = 1)
        {
            Events.Add(new SimEvent(SimEventKind.Notice, brother, amount: importance, key: TextOfSeason(key)));
        }

        /// <summary>Außerhalb des Winters geht eine Fassung mit der Endung _mild vor, wenn es sie in Content/texts gibt.</summary>
        public string TextOfSeason(string key)
        {
            string mild = Floor.Season == Season.Winter ? key : key + "_mild";
            return Content.Texts.Contains(mild) ? mild : key;
        }

        /// <summary>Startzahl der Ebene, auf der der Lauf gerade steht.</summary>
        public static ulong SeedOf(RunState run)
        {
            return run.Seed + (ulong)run.Floor * SeedPerFloor + (ulong)run.Setbacks * SeedPerSetback
                + (ulong)(run.Stage - 1) * SeedPerStage;
        }
    }
}
