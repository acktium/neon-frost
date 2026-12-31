using System;
using System.IO;
using System.Text;

namespace NeonFrost.Host
{
    /// <summary>Liest eine WAV-Datei mit 16 Bit PCM; alles andere ist ein lauter Fehler mit Dateiname.</summary>
    internal sealed class WavFile
    {
        private const int HeaderBytes = 12;
        private const int ChunkHeaderBytes = 8;

        public int Channels { get; private set; }
        public int SampleRate { get; private set; }

        /// <summary>Werte von -1 bis 1, bei Stereo abwechselnd links und rechts.</summary>
        public float[] Samples { get; private set; }

        public int Frames => Samples.Length / Channels;

        /// <param name="name">Nur für die Fehlermeldung.</param>
        public static WavFile Parse(byte[] data, string name)
        {
            Require(data.Length > HeaderBytes && Tag(data, 0) == "RIFF" && Tag(data, 8) == "WAVE", name, "kein WAV-Kopf");
            var wav = new WavFile();
            for (int at = HeaderBytes; at + ChunkHeaderBytes <= data.Length;)
            {
                int length = BitConverter.ToInt32(data, at + 4);
                int body = at + ChunkHeaderBytes;
                Require(length >= 0 && length <= data.Length - body, name, "abgeschnitten");
                if (Tag(data, at) == "fmt ")
                {
                    Require(length >= 16 && BitConverter.ToInt16(data, body) == 1 && BitConverter.ToInt16(data, body + 14) == 16,
                        name, "erlaubt ist nur PCM mit 16 Bit");
                    wav.Channels = BitConverter.ToInt16(data, body + 2);
                    wav.SampleRate = BitConverter.ToInt32(data, body + 4);
                    Require(wav.Channels == 1 || wav.Channels == 2, name, "erlaubt sind nur mono und stereo");
                }
                else if (Tag(data, at) == "data" && wav.Channels > 0)
                {
                    wav.Samples = new float[length / 2 / wav.Channels * wav.Channels];
                    for (int i = 0; i < wav.Samples.Length; i++)
                    {
                        wav.Samples[i] = BitConverter.ToInt16(data, body + i * 2) / 32768f;
                    }

                    return wav;
                }

                // Abschnitte beginnen immer an einer geraden Stelle.
                at = body + length + (length & 1);
            }

            throw new InvalidDataException("Der Klang " + name + " enthält keine Klangdaten.");
        }

        private static string Tag(byte[] data, int at) => Encoding.ASCII.GetString(data, at, 4);

        private static void Require(bool isGood, string name, string reason)
        {
            if (!isGood)
            {
                throw new InvalidDataException("Der Klang " + name + " ist unlesbar: " + reason + ".");
            }
        }
    }
}
