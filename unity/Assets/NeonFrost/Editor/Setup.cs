using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NeonFrost.EditorTools
{
    /// <summary>
    /// Richtet das Unity-Projekt ein: Einstellungen, URP mit 2D-Renderer, leere Startszene. Mehrfaches Ausführen
    /// schadet nicht; vorhandene Dateien bleiben. Alles Übrige baut das Spiel beim Start aus Code.
    /// </summary>
    public static class Setup
    {
        public const string ScenePath = "Assets/Start.unity";

        private const string SettingsFolder = "Assets/Settings";
        private const string PipelinePath = SettingsFolder + "/NeonFrostURP.asset";
        private const string RendererPath = SettingsFolder + "/NeonFrostRenderer2D.asset";
        private const string PostProcessPath = "/Runtime/Data/PostProcessData.asset";
        private const int NewInputSystemOnly = 1;

        [MenuItem("NEON FROST/Projekt einrichten")]
        public static void Run()
        {
            // Im Menü darf eine offene, geänderte Szene nicht verloren gehen.
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var problems = new List<string>();
            Directory.CreateDirectory(SettingsFolder);
            AssetDatabase.Refresh();
            SetPlayer(problems);
            SetPipeline(problems);
            CreateScene();
            AssetDatabase.SaveAssets();
            foreach (string problem in problems)
            {
                Debug.LogError("Projekt einrichten: " + problem);
            }

            if (problems.Count == 0)
            {
                Debug.Log("EINRICHTEN OK. Wenn Unity vorher anders eingestellt war: einmal schließen und neu öffnen (Eingabe).");
            }

            if (Application.isBatchMode && problems.Count > 0)
            {
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Wahr, wenn Run schon gelaufen ist.</summary>
        public static bool IsDone()
        {
            return GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset && File.Exists(ScenePath)
                && PlayerSettings.colorSpace == ColorSpace.Gamma;
        }

        private static void SetPlayer(List<string> problems)
        {
            PlayerSettings.companyName = "NeonFrost";
            PlayerSettings.productName = "NEON FROST";

            // Bilder, Lampen und Tönungen der Vorlage sind in Gamma gemischt. Linear verschwanden Lampen und Feuerschein fast.
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;

            // F11 und Alt+Enter wertet GameApp aus und speichert die Wahl; Unitys eigener Wechsel käme ihm dazwischen.
            PlayerSettings.allowFullscreenSwitch = false;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

            // Für diese beiden gibt es keinen öffentlichen Schalter; fehlt das Feld eines Tages, wird es gemeldet.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            SerializedProperty input = settings.FindProperty("activeInputHandler");
            SerializedProperty analytics = settings.FindProperty("submitAnalytics");
            if (input == null || analytics == null)
            {
                problems.Add("Eingabe oder Statistik ließ sich nicht einstellen. Von Hand: Project Settings > Player > "
                    + "Active Input Handling = Input System Package (New); Statistik (Analytics) aus.");
                return;
            }

            input.intValue = NewInputSystemOnly;
            analytics.boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetPipeline(List<string> problems)
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                Renderer2DData renderer = CreateRenderer(problems);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = true;
                pipeline.msaaSampleCount = 1;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int chosen = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;

                // Warum VSync aus ist, steht in Host/DisplaySettings (L-01).
                QualitySettings.vSyncCount = 0;
            }

            QualitySettings.SetQualityLevel(chosen, false);
        }

        private static Renderer2DData CreateRenderer(List<string> problems)
        {
            var renderer = ScriptableObject.CreateInstance<Renderer2DData>();
            AssetDatabase.CreateAsset(renderer, RendererPath);
            ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);

            // Ohne diese Daten bliebe die Nachbearbeitung (Bloom, Vignette) still aus. Unitys eigenes Menü setzt sie genauso.
            var post = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + PostProcessPath);
            var fields = new SerializedObject(renderer);
            SerializedProperty slot = fields.FindProperty("m_PostProcessData");
            if (post == null || slot == null)
            {
                problems.Add("Bloom und Vignette sind aus. Von Hand: " + RendererPath + " wählen und Post Process Data zuweisen.");
                return renderer;
            }

            slot.objectReferenceValue = post;
            fields.ApplyModifiedPropertiesWithoutUndo();
            return renderer;
        }

        private static void CreateScene()
        {
            if (!File.Exists(ScenePath))
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
