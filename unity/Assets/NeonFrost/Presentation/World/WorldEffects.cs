using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Hält alles Kurzlebige der Welt: Teilchen, Spuren, Ringe, Lichtblitze, Strahlen. Es entsteht nur aus Ereignissen und
    /// wirkt nie auf das Spiel zurück. Gerechnet wird in Spielzeit; in der Pause steht alles still.
    /// </summary>
    internal sealed class WorldEffects
    {
        private const int MaxCorpses = 48;
        private const int MaxMarks = 96;
        private const int MaxLitter = 96;
        private const int MaxTracks = 220;
        private const int MaxRings = 10;
        private const int MaxLights = 8;
        private const int MaxBeams = 24;

        private readonly EffectSpawner _spawner;
        private readonly EffectPainter _painter;

        public WorldEffects(ContentDb content, SpriteCatalog sprites, CharacterArt art, ActorLooks looks)
        {
            Particles = new Particles(sprites);
            _spawner = new EffectSpawner(content, sprites, art, looks, this);
            _painter = new EffectPainter(sprites, this);
        }

        public Particles Particles { get; }

        /// <summary>Besiegte.</summary>
        public Decals Corpses { get; } = new Decals(MaxCorpses);

        /// <summary>Flecken, Ruß und Trümmer.</summary>
        public Decals Marks { get; } = new Decals(MaxMarks);

        /// <summary>Hülsen; eigener Vorrat, damit sie nichts Wichtiges verdrängen.</summary>
        public Decals Litter { get; } = new Decals(MaxLitter);

        /// <summary>Fußspuren der Brüder.</summary>
        public Decals Tracks { get; } = new Decals(MaxTracks);

        public FlashList Rings { get; } = new FlashList(MaxRings);
        public FlashList Lights { get; } = new FlashList(MaxLights);
        public FlashList Beams { get; } = new FlashList(MaxBeams);

        /// <summary>Neue Ebene: nichts von der alten bleibt.</summary>
        public void Clear()
        {
            Particles.Clear();
            Corpses.Clear();
            Marks.Clear();
            Litter.Clear();
            Tracks.Clear();
            Rings.Clear();
            Lights.Clear();
            Beams.Clear();
        }

        public void Apply(IReadOnlyList<SimEvent> events, FloorState floor)
        {
            for (int i = 0; i < events.Count; i++)
            {
                _spawner.Spawn(events[i], floor);
            }
        }

        public void Update(float deltaSeconds)
        {
            Particles.Update(deltaSeconds);
            Corpses.Update(deltaSeconds);
            Marks.Update(deltaSeconds);
            Litter.Update(deltaSeconds);
            Tracks.Update(deltaSeconds);
            Rings.Update(deltaSeconds);
            Lights.Update(deltaSeconds);
            Beams.Update(deltaSeconds);
        }

        public void Paint(PaintScene scene)
        {
            _painter.Paint(scene);
        }
    }
}
