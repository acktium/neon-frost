using NeonFrost.Core.Api;
using NeonFrost.Presentation.App;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NeonFrost.Host
{
    /// <summary>Stellt Vollbild, Auflösung, Feinheit der Welt und Bildtakt nach den Optionen der Brüder.</summary>
    internal sealed class DisplaySettings
    {
        private const float WindowShare = 0.8f;

        private (int, int, bool)? _shown;

        /// <summary>
        /// VSync bleibt aus (L-01): In der Python-Fassung blockierte es auf diesem Rechner auf 24 Bilder je Sekunde. Der Kern
        /// rechnet 60 Schritte, mehr Bilder kosteten nur Strom; auf schwachen Rechnern genügen 30. -vsync schaltet es zum Vergleichen ein.
        /// </summary>
        public DisplaySettings(bool usesVSync) => QualitySettings.vSyncCount = usesVSync ? 1 : 0;

        /// <summary>Zeichnet die Welt gröber; die Oberfläche bleibt scharf. Nicht im Editor: Es schriebe in die Datei.</summary>
        public static void ShowDetail(AppSettings settings)
        {
            if (!Application.isEditor)
            {
                UniversalRenderPipeline.asset.renderScale = settings.Value("detail");
            }
        }

        public void Apply(AppSettings settings)
        {
            Application.targetFrameRate = QualitySettings.vSyncCount > 0 ? -1 : (int)(Sim.TickRate / settings.Value("frame_rate"));
            ShowDetail(settings);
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
