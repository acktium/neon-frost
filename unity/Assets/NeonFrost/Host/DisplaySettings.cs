using NeonFrost.Presentation.App;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>Stellt Vollbild, Auflösung und Bildtakt; die Wahl der Brüder kommt aus den Optionen "display" und "resolution".</summary>
    internal sealed class DisplaySettings
    {
        private const int FramesPerSecond = 60;
        private const float WindowShare = 0.8f;

        private (int, int, bool)? _shown;

        /// <summary>
        /// VSync bleibt aus (L-01): In der Python-Fassung blockierte es auf diesem Rechner auf 24 Bilder je Sekunde. Der Kern
        /// rechnet 60 Schritte, mehr Bilder kosteten nur Strom. -vsync schaltet es zum Vergleichen ein.
        /// </summary>
        public DisplaySettings(bool usesVSync)
        {
            QualitySettings.vSyncCount = usesVSync ? 1 : 0;
            Application.targetFrameRate = usesVSync ? -1 : FramesPerSecond;
        }

        /// <summary>Tut nur etwas, wenn sich die Wahl geändert hat.</summary>
        public void Apply(AppSettings settings)
        {
            bool isWindow = settings.IsWindow;
            bool hasSize = settings.TryGetSize(out int chosenWidth, out int chosenHeight);
            (int, int, bool) wanted = (chosenWidth, chosenHeight, isWindow);
            if (Application.isEditor || _shown == wanted)
            {
                return;
            }

            _shown = wanted;
            float share = isWindow ? WindowShare : 1f;
            int width = hasSize ? chosenWidth : Mathf.RoundToInt(Display.main.systemWidth * share);
            int height = hasSize ? chosenHeight : Mathf.RoundToInt(Display.main.systemHeight * share);
            Screen.SetResolution(width, height, isWindow ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        }
    }
}
