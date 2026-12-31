using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Audio;

namespace NeonFrost.Presentation.Tests.Audio
{
    /// <summary>Spielt einem AudioDirector Bild für Bild vor, was in einer Testwelt geschieht, und merkt sich alle Klänge.</summary>
    internal sealed class AudioRig
    {
        public const float Frame = 1f / 60f;
        private static readonly string[] NoSounds = Array.Empty<string>();

        private readonly AudioDirector _director = new AudioDirector(TestContent.Db);
        private readonly AppSettings _settings = new AppSettings(TestContent.Db);

        public AudioRig(params string[] rows) : this(new TestWorld(rows))
        {
        }

        public AudioRig(TestWorld world)
        {
            World = world;
        }

        public static ContentDb Content => TestContent.Db;
        public TestWorld World { get; }
        public AudioPlan Plan { get; } = new AudioPlan();
        public List<SoundPlay> Heard { get; } = new List<SoundPlay>();

        public void Fill(float deltaSeconds = Frame, AudioScene scene = AudioScene.Floor, params SimEvent[] events)
        {
            Plan.Clear();
            _director.Fill(Plan, new AudioInput
            {
                Events = events, Floor = World.Floor, Scene = scene, UiSounds = NoSounds, DeltaSeconds = deltaSeconds
            }, _settings);
            Heard.AddRange(Plan.Sounds);
        }

        public void Hear(params SimEvent[] events)
        {
            Fill(Frame, AudioScene.Floor, events);
        }

        public void Wait(float seconds, float step = 0.05f)
        {
            for (int i = 0; i < (int)Math.Round(seconds / step); i++)
            {
                Fill(step);
            }
        }

        public int Count(string sound)
        {
            return Heard.Count(play => play.Sound == sound);
        }

        public LoopTarget Loop(string sound)
        {
            return Plan.Loops.SingleOrDefault(loop => loop.Sound == sound);
        }

        /// <summary>Pegel eines Klangs direkt am Ohr eines Bruders, alle Regler voll.</summary>
        public static float AtEar(string sound, float factor)
        {
            return Content.Sounds[sound].Volume * factor * Content.Tuning.Audio.EffectFactor;
        }
    }
}
