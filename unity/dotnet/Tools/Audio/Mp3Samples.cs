using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace NeonFrost.Tools.Audio
{
    /// <summary>
    /// Liest mp3-Dateien mit dem Decoder von Windows (Media Foundation) in den Speicher, ohne Ton und ohne Zusatzpaket.
    /// </summary>
    internal sealed class Mp3Samples
    {
        private const int Version = 0x00020070;
        private const uint FirstAudioStream = 0xFFFFFFFD;
        private const uint EndOfStream = 2;
        private const int BytesPerSample = sizeof(float);

        private static readonly Guid MajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid SubType = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid Audio = new Guid("73647561-0000-0010-8000-00aa00389b71");
        private static readonly Guid FloatSamples = new Guid("00000003-0000-0010-8000-00aa00389b71");
        private static readonly Guid ChannelCount = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        private static readonly Guid SamplesPerSecond = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");

        private Mp3Samples(float[] values, int channels, int sampleRate)
        {
            Values = values;
            Channels = channels;
            SampleRate = sampleRate;
        }

        public float[] Values { get; }
        public int Channels { get; }
        public int SampleRate { get; }

        /// <summary>Liest die ganze Datei; null mit Grund, wenn es nicht geht.</summary>
        public static Mp3Samples Read(string path, out string problem)
        {
            problem = "Musik im Format mp3 kann dieser Befehl nur unter Windows messen; eine wav-Datei geht überall.";
            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            problem = "Windows konnte " + Path.GetFileName(path) + " nicht lesen (keine mp3-Datei oder beschädigt).";
            if (NativeMedia.MFStartup(Version, 0) < 0)
            {
                return null;
            }

            Mp3Samples result = Decode(path);
            _ = NativeMedia.MFShutdown();
            problem = result == null ? problem : "";
            return result;
        }

        private static Mp3Samples Decode(string path)
        {
            if (NativeMedia.MFCreateSourceReaderFromURL(path, IntPtr.Zero, out IMediaReader reader) < 0
                || NativeMedia.MFCreateMediaType(out IMediaType wanted) < 0)
            {
                return null;
            }

            Guid majorKey = MajorType;
            Guid subKey = SubType;
            Guid audio = Audio;
            Guid samples = FloatSamples;
            wanted.SetGUID(ref majorKey, ref audio);
            wanted.SetGUID(ref subKey, ref samples);
            if (reader.SetCurrentMediaType(FirstAudioStream, IntPtr.Zero, wanted) < 0
                || reader.GetCurrentMediaType(FirstAudioStream, out IMediaType actual) < 0)
            {
                return null;
            }

            Guid channelKey = ChannelCount;
            Guid rateKey = SamplesPerSecond;
            if (actual.GetUINT32(ref channelKey, out int channels) < 0 || actual.GetUINT32(ref rateKey, out int rate) < 0)
            {
                return null;
            }

            float[] values = ReadAll(reader);
            return values.Length == 0 ? null : new Mp3Samples(values, channels, rate);
        }

        private static float[] ReadAll(IMediaReader reader)
        {
            var parts = new List<float[]>();
            int total = 0;
            while (reader.ReadSample(FirstAudioStream, 0, out _, out uint flags, out _, out IMediaSample sample) >= 0)
            {
                if (sample != null && sample.ConvertToContiguousBuffer(out IMediaBuffer buffer) >= 0
                    && buffer.Lock(out IntPtr data, out _, out int length) >= 0)
                {
                    var part = new float[length / BytesPerSample];
                    Marshal.Copy(data, part, 0, part.Length);
                    buffer.Unlock();
                    parts.Add(part);
                    total += part.Length;
                }

                if ((flags & EndOfStream) != 0)
                {
                    break;
                }
            }

            var all = new float[total];
            int at = 0;
            foreach (float[] part in parts)
            {
                part.CopyTo(all, at);
                at += part.Length;
            }

            return all;
        }
    }
}
