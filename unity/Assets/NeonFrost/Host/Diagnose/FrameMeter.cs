using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;

namespace NeonFrost.Host.Diagnose
{
    /// <summary>
    /// Misst je Bild die Zeit bis zum fertig gezeichneten Bild und davon den Anteil von Spiel und Bildaufbau. Es wartet jedes
    /// Mal auf die Grafikkarte; im Spiel arbeiten beide nebeneinander, die Werte sind also eher zu schlecht als zu gut.
    /// </summary>
    internal sealed class FrameMeter
    {
        // Eine Sekunde einlaufen: Vorräte füllen sich, Shader werden vorbereitet.
        private const int WarmupFrames = 60;
        private const int WorstShare = 100;

        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly List<double> _whole = new List<double>();
        private readonly List<double> _work = new List<double>();
        private readonly Texture2D _pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);

        /// <summary>Spiel gerechnet und Bild bestellt; ab hier arbeitet nur noch Unity.</summary>
        public void EndWork() => _work.Add(_clock.Elapsed.TotalMilliseconds);

        /// <summary>Wartet, bis das Bild fertig ist, und beginnt das nächste.</summary>
        public void EndFrame(RenderTexture picture)
        {
            RenderTexture.active = picture;
            _pixel.ReadPixels(new Rect(0f, 0f, 1f, 1f), 0, 0);
            RenderTexture.active = null;
            _whole.Add(_clock.Elapsed.TotalMilliseconds);
            _clock.Restart();
        }

        public string Describe()
        {
            return Show(_whole) + "; davon Spiel und Bildaufbau " + Show(_work) + "; " + SystemInfo.graphicsDeviceName;
        }

        private static string Show(List<double> times)
        {
            List<double> sorted = times.GetRange(WarmupFrames, times.Count - WarmupFrames);
            sorted.Sort();
            return string.Format(CultureInfo.InvariantCulture,
                "{0} Bilder, Mittel {1:0.0} ms, Median {2:0.0} ms, schlechtestes 1 % {3:0.0} ms", sorted.Count, Mean(sorted),
                sorted[sorted.Count / 2], Mean(sorted.GetRange(sorted.Count - sorted.Count / WorstShare, sorted.Count / WorstShare)));
        }

        private static double Mean(List<double> times)
        {
            double sum = 0.0;
            times.ForEach(time => sum += time);
            return sum / times.Count;
        }
    }
}
