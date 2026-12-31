using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Host;

namespace NeonFrost.Tools.Audio
{
    /// <summary>
    /// Misst Musikstücke und schlägt den Ausgleich vor: Das leiseste Stück bleibt, wie es ist, die anderen werden herabgesetzt.
    /// </summary>
    internal sealed class MusicLevels
    {
        private const float MinGain = 0.35f;
        private const string WaveExtension = ".wav";
        private const string Mp3Extension = ".mp3";

        private MusicLevels(string file, WaveMeasure wave)
        {
            File = file;
            Seconds = wave.Seconds;
            Rms = wave.Rms;
            Peak = wave.Peak;
        }

        public string File { get; }
        public float Seconds { get; }
        public float Rms { get; }
        public float Peak { get; }

        public static bool CanRead(string file)
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            return extension == WaveExtension || extension == Mp3Extension;
        }

        /// <summary>Misst eine Datei; null, wenn sie sich nicht lesen lässt (problem sagt, warum).</summary>
        public static MusicLevels Measure(string path, out string problem)
        {
            problem = "";
            string name = Path.GetFileName(path);
            if (Path.GetExtension(path).ToLowerInvariant() == WaveExtension)
            {
                WavFile wave = WavFile.Parse(System.IO.File.ReadAllBytes(path), name);
                return new MusicLevels(name, new WaveMeasure(wave.Samples, wave.Channels, wave.SampleRate));
            }

            Mp3Samples mp3 = Mp3Samples.Read(path, out problem);
            return mp3 == null ? null : new MusicLevels(name, new WaveMeasure(mp3.Values, mp3.Channels, mp3.SampleRate));
        }

        /// <summary>Der leiseste Effektivwert; an ihm richten sich alle aus. Stille Dateien zählen nicht.</summary>
        public static float Quietest(IEnumerable<MusicLevels> all)
        {
            return all.Where(track => track.Rms > 0f).Select(track => track.Rms).DefaultIfEmpty(0f).Min();
        }

        /// <summary>Ausgleich für ein Stück, 0,35 bis 1.</summary>
        public static float GainOf(float rms, float quietest)
        {
            return rms <= 0f ? 1f : Math.Clamp(quietest / rms, MinGain, 1f);
        }

        /// <summary>Der Eintrag, wie er in Content/music/music.json gehört.</summary>
        public static MusicTrackDef FindTrack(MusicDef music, string file)
        {
            return music.Tracks.All.FirstOrDefault(track => string.Equals(track.File, file, StringComparison.OrdinalIgnoreCase));
        }
    }
}
