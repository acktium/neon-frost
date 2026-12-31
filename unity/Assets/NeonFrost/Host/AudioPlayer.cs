using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Presentation.Audio;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>
    /// Spielt einen fertigen Tonplan ab: Effekte aus einem festen Vorrat an Quellen, Schleifen mit gleitendem Pegel, Musik.
    /// Pegel, Panorama und Dumpfheit stehen im Plan; hier wird nichts entschieden außer, welche Quelle weicht.
    /// </summary>
    internal sealed class AudioPlayer
    {
        private const int VoiceCount = 24;

        // Schleifen ohne eigene Angabe kommen in einer halben Sekunde; sofort hieße Knacken.
        private const float DefaultGlidePerSecond = 2f;

        private readonly Voice[] _voices = new Voice[VoiceCount];
        private readonly Dictionary<string, Voice> _loops = new Dictionary<string, Voice>();
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly DefTable<SoundDef> _sounds;
        private readonly ContentFolder _folder;
        private readonly Transform _parent;
        private readonly MusicPlayer _music;

        public AudioPlayer(Transform parent, ContentDb content, ContentFolder folder)
        {
            _parent = parent;
            _sounds = content.Sounds;
            _folder = folder;
            _music = new MusicPlayer(parent, content, folder, ClipOf);
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = new Voice(parent, "Klang");
            }

            foreach (SoundDef sound in _sounds.All)
            {
                // Auch die großen Schleifen: Erst beim Gebrauch geladen, stockte das Bild beim ersten Schneesturm.
                for (int i = 0; i < sound.Files.Count; i++)
                {
                    ClipOf(sound, i);
                }
            }
        }

        public void Apply(AudioPlan plan, float deltaSeconds)
        {
            foreach (SoundPlay play in plan.Sounds)
            {
                Play(play);
            }

            foreach (Voice loop in _loops.Values)
            {
                loop.Wanted = 0f;
            }

            foreach (LoopTarget target in plan.Loops)
            {
                Voice loop = _loops.TryGetValue(target.Sound, out Voice known) ? known : StartLoop(_sounds[target.Sound]);
                loop.Wanted = target.Gain;
                loop.Tune(target.Pan, target.Muffle);
            }

            foreach (Voice loop in _loops.Values)
            {
                Glide(loop, deltaSeconds);
            }

            _music.Apply(plan.Music, deltaSeconds);
        }

        private void Play(in SoundPlay play)
        {
            SoundDef sound = _sounds[play.Sound];
            Voice voice = FreeVoice(sound);
            if (voice == null)
            {
                return;
            }

            voice.Sound = sound;
            voice.StartedAt = Time.unscaledTime;
            voice.Source.clip = ClipOf(sound, play.File);
            voice.Source.volume = play.Gain;
            voice.Source.pitch = play.Pitch > 0f ? play.Pitch : 1f;
            voice.Tune(play.Pan, play.Muffle);
            voice.Source.Play();
        }

        // Ist alles belegt, weicht der unwichtigste, dann der älteste Klang; Pflichtklänge weichen nie.
        private Voice FreeVoice(SoundDef sound)
        {
            Voice weakest = null;
            foreach (Voice voice in _voices)
            {
                if (!voice.Source.isPlaying)
                {
                    return voice;
                }

                if (!voice.Sound.IsMandatory && (weakest == null || voice.Sound.Priority < weakest.Sound.Priority
                    || (voice.Sound.Priority == weakest.Sound.Priority && voice.StartedAt < weakest.StartedAt)))
                {
                    weakest = voice;
                }
            }

            return weakest != null && (sound.IsMandatory || sound.Priority >= weakest.Sound.Priority) ? weakest : null;
        }

        private Voice StartLoop(SoundDef sound)
        {
            var loop = new Voice(_parent, "Schleife") { Sound = sound };
            loop.Source.clip = ClipOf(sound, 0);
            loop.Source.loop = true;
            loop.Source.volume = 0f;
            _loops.Add(sound.Id, loop);
            return loop;
        }

        private static void Glide(Voice loop, float deltaSeconds)
        {
            float speed = loop.Sound.GlidePerSecond > 0f ? loop.Sound.GlidePerSecond : DefaultGlidePerSecond;
            loop.Source.volume = Mathf.MoveTowards(loop.Source.volume, loop.Wanted, speed * deltaSeconds);
            bool isAudible = loop.Source.volume > 0f;
            if (isAudible && !loop.Source.isPlaying)
            {
                loop.Source.Play();
            }
            else if (!isAudible && loop.Source.isPlaying)
            {
                loop.Source.Stop();
            }
        }

        private AudioClip ClipOf(SoundDef sound, int file)
        {
            string name = sound.Files[file];
            if (!_clips.TryGetValue(name, out AudioClip clip))
            {
                WavFile wav = WavFile.Parse(File.ReadAllBytes(_folder.SoundFile(name)), name);
                clip = AudioClip.Create(name, wav.Frames, wav.Channels, wav.SampleRate, false);
                clip.SetData(wav.Samples, 0);
                _clips.Add(name, clip);
            }

            return clip;
        }

        /// <summary>Hält eine Quelle mit ihrem Tiefpass und dem Klang, der gerade darauf liegt.</summary>
        private sealed class Voice
        {
            private readonly AudioLowPassFilter _filter;

            public Voice(Transform parent, string name)
            {
                Source = NewSource(parent, name);
                _filter = Source.gameObject.AddComponent<AudioLowPassFilter>();
                _filter.enabled = false;
            }

            public AudioSource Source { get; }
            public SoundDef Sound { get; set; }
            public float StartedAt { get; set; }

            /// <summary>Nur Schleifen: Pegel, zu dem sie gleitet.</summary>
            public float Wanted { get; set; }

            /// <summary>Stufen des Tiefpasses wie in der Vorlage.</summary>
            public void Tune(float pan, float muffle)
            {
                Source.panStereo = pan;
                _filter.enabled = muffle >= 0.25f;
                _filter.cutoffFrequency = muffle >= 0.75f ? 750f : muffle >= 0.45f ? 1300f : 2200f;
            }
        }

        public static AudioSource NewSource(Transform parent, string name)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            AudioSource source = holder.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
