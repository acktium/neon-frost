using System;

namespace NeonFrost.Tools.Audio
{
    /// <summary>
    /// Misst einen Klang: Pegel, Übersteuerung, Ränder und Naht. Die Werte liegen verschränkt nach Kanal, zwischen -1 und 1.
    /// </summary>
    internal sealed class WaveMeasure
    {
        private const float LoudSample = 0.9f;
        private const double UsualShare = 0.999;
        private const int Parts = 8;

        private readonly float[] samples;
        private readonly int channels;

        public WaveMeasure(float[] samples, int channels, int sampleRate)
        {
            this.samples = samples;
            this.channels = channels;
            Frames = samples.Length / channels;
            Seconds = Frames / (float)sampleRate;
            double sum = 0d;
            int loud = 0;
            foreach (float sample in samples)
            {
                float size = MathF.Abs(sample);
                Peak = MathF.Max(Peak, size);
                sum += (double)sample * sample;
                loud += size > LoudSample ? 1 : 0;
            }

            Rms = Root(sum, samples.Length);
            LoudShare = samples.Length == 0 ? 0f : loud / (float)samples.Length;
        }

        public int Frames { get; }
        public float Seconds { get; }

        /// <summary>Größter Ausschlag, 0 bis 1.</summary>
        public float Peak { get; }

        /// <summary>Effektivwert, das Maß der Lautheit.</summary>
        public float Rms { get; }

        /// <summary>Anteil der Werte über 0,9.</summary>
        public float LoudShare { get; }

        /// <summary>Größter Ausschlag im ersten und letzten Augenblick; ist er hoch, knackt es am Rand.</summary>
        public float Edge()
        {
            float edge = 0f;
            for (int c = 0; c < channels; c++)
            {
                edge = MathF.Max(edge, MathF.Max(MathF.Abs(At(0, c)), MathF.Abs(At(Frames - 1, c))));
            }

            return edge;
        }

        /// <summary>Längste Folge von Werten genau auf dem Höchstwert; so sieht eine abgeschnittene Welle aus.</summary>
        public int LongestFlatTop()
        {
            int longest = 0;
            for (int c = 0; c < channels; c++)
            {
                float top = 0f;
                for (int i = 0; i < Frames; i++)
                {
                    top = MathF.Max(top, MathF.Abs(At(i, c)));
                }

                int run = 0;
                for (int i = 0; i < Frames; i++)
                {
                    run = top > 0f && MathF.Abs(At(i, c)) >= top ? run + 1 : 0;
                    longest = Math.Max(longest, run);
                }
            }

            return longest;
        }

        /// <summary>Sprung vom letzten zum ersten Wert und der im Klang übliche Sprung.</summary>
        public (float Value, float Usual) Seam()
        {
            float seam = 0f;
            for (int c = 0; c < channels; c++)
            {
                seam = MathF.Max(seam, MathF.Abs(At(0, c) - At(Frames - 1, c)));
            }

            return (seam, Usual(1));
        }

        /// <summary>Knick über die Naht und der im Klang übliche Knick.</summary>
        public (float Value, float Usual) Bend()
        {
            float bend = 0f;
            for (int c = 0; c < channels; c++)
            {
                for (int i = Frames - 3; i < Frames + 1; i++)
                {
                    bend = MathF.Max(bend, MathF.Abs(Around(i, c) - 2f * Around(i + 1, c) + Around(i + 2, c)));
                }
            }

            return (bend, Usual(2));
        }

        /// <summary>Effektivwert des leisesten Achtels.</summary>
        public float QuietestPart()
        {
            float quietest = float.MaxValue;
            for (int part = 0; part < Parts; part++)
            {
                int from = (int)((long)Frames * part / Parts) * channels;
                int to = (int)((long)Frames * (part + 1) / Parts) * channels;
                double sum = 0d;
                for (int i = from; i < to; i++)
                {
                    sum += (double)samples[i] * samples[i];
                }

                quietest = MathF.Min(quietest, Root(sum, to - from));
            }

            return quietest;
        }

        // Fast alle Schritte (99,9 %) sind kleiner als dieser Wert.
        private float Usual(int order)
        {
            int perChannel = Frames - order;
            if (perChannel <= 0)
            {
                return 0f;
            }

            var steps = new float[perChannel * channels];
            for (int i = 0; i < perChannel; i++)
            {
                for (int c = 0; c < channels; c++)
                {
                    float step = order == 1 ? At(i + 1, c) - At(i, c) : At(i + 2, c) - 2f * At(i + 1, c) + At(i, c);
                    steps[i * channels + c] = MathF.Abs(step);
                }
            }

            Array.Sort(steps);
            return steps[(int)((steps.Length - 1) * UsualShare)];
        }

        private float At(int frame, int channel) => samples[frame * channels + channel];

        private float Around(int frame, int channel) => At((frame + Frames) % Frames, channel);

        private static float Root(double sum, int count) => count == 0 ? 0f : (float)Math.Sqrt(sum / count);
    }
}
