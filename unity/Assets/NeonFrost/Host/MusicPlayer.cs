using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Presentation.Audio;
using UnityEngine;
using UnityEngine.Networking;

namespace NeonFrost.Host
{
    /// <summary>
    /// Spielt Musik auf zwei Quellen und blendet zwischen ihnen. Alle mp3 laden ab dem Start im Hintergrund, solange ist es still.
    /// Ein Stück geht dort weiter, wo es unterbrochen wurde.
    /// </summary>
    internal sealed class MusicPlayer
    {
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, UnityWebRequest> _loading = new Dictionary<string, UnityWebRequest>();
        private readonly Dictionary<string, int> _positions = new Dictionary<string, int>();
        private readonly ContentDb _content;
        private readonly Func<SoundDef, int, AudioClip> _soundClip;
        private Deck _current;
        private Deck _previous;

        public MusicPlayer(Transform parent, ContentDb content, ContentFolder folder, Func<SoundDef, int, AudioClip> soundClip)
        {
            _content = content;
            _soundClip = soundClip;
            _current = new Deck(AudioPlayer.NewSource(parent, "Musik 1"));
            _previous = new Deck(AudioPlayer.NewSource(parent, "Musik 2"));
            foreach (MusicTrackDef track in content.Music.Tracks.All)
            {
                Load(track, folder.FindMusic(track.File));
            }
        }

        public void Apply(in MusicWish wish, float deltaSeconds)
        {
            string track = wish.Track ?? "";
            if (track != _current.Track)
            {
                Switch(track);
            }

            _current.Gain = wish.Gain;
            AudioClip clip = track.Length > 0 && !_current.Source.isPlaying ? ClipOf(track) : null;
            if (clip != null)
            {
                _positions.TryGetValue(track, out int position);
                _current.Start(clip, _content.Music.ResumesPosition && position < clip.samples ? position : 0);
            }

            _current.Fade(_current.Source.isPlaying ? 1f : 0f, wish.FadeInSeconds, deltaSeconds);
            _previous.Fade(0f, wish.FadeOutSeconds, deltaSeconds);
            if (_previous.Phase <= 0f)
            {
                Stop(_previous);
            }
        }

        // Kehrt das eben ausgeblendete Stück zurück, läuft es ab seinem jetzigen Pegel einfach weiter.
        private void Switch(string track)
        {
            Deck old = _current;
            _current = _previous;
            _previous = old;
            if (_current.Track != track)
            {
                Stop(_current);
                _current.Track = track;
            }
        }

        private void Stop(Deck deck)
        {
            if (deck.Source.isPlaying)
            {
                _positions[deck.Track] = deck.Source.timeSamples;
                deck.Source.Stop();
            }

            deck.Phase = 0f;
            deck.Track = "";
        }

        private void Load(MusicTrackDef track, string path)
        {
            if (path == null)
            {
                Debug.LogError("Das Musikstück " + track.File + " fehlt im Ordner music; es bleibt still.");
                return;
            }

            UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.MPEG);
            ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
            request.SendWebRequest();
            _loading.Add(track.Id, request);
        }

        /// <summary>Null, solange das Stück lädt oder wenn es fehlt; auch eine Schleife aus sounds.json darf Musik sein.</summary>
        private AudioClip ClipOf(string track)
        {
            if (_content.Sounds.Contains(track))
            {
                return _soundClip(_content.Sounds[track], 0);
            }

            if (_loading.TryGetValue(track, out UnityWebRequest request) && request.isDone)
            {
                _loading.Remove(track);
                if (request.result == UnityWebRequest.Result.Success)
                {
                    _clips.Add(track, DownloadHandlerAudioClip.GetContent(request));
                }
                else
                {
                    Debug.LogError("Das Musikstück " + track + " lässt sich nicht laden: " + request.error);
                }

                request.Dispose();
            }

            return _clips.TryGetValue(track, out AudioClip clip) ? clip : null;
        }

        /// <summary>Hält eine der beiden Musikquellen und ihre Blende.</summary>
        private sealed class Deck
        {
            public readonly AudioSource Source;

            public Deck(AudioSource source)
            {
                Source = source;
                source.loop = true;
                source.volume = 0f;
            }

            public string Track { get; set; } = "";
            public float Gain { get; set; }

            /// <summary>0 still, 1 voll; der Pegel folgt sin², damit beide Stücke zusammen gleich laut bleiben.</summary>
            public float Phase { get; set; }

            public void Start(AudioClip clip, int position)
            {
                Source.clip = clip;
                Source.timeSamples = position;
                Source.volume = 0f;
                Source.Play();
            }

            public void Fade(float target, float seconds, float deltaSeconds)
            {
                Phase = seconds > 0f ? Mathf.MoveTowards(Phase, target, deltaSeconds / seconds) : target;
                float level = Mathf.Sin(Phase * Mathf.PI * 0.5f);
                Source.volume = Gain * level * level;
            }
        }
    }
}
