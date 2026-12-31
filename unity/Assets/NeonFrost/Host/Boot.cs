using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Host.Diagnose;
using NeonFrost.Presentation.App;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace NeonFrost.Host
{
    /// <summary>Startet das Spiel aus jeder Szene: lädt die Inhalte, baut alles aus Code und übergibt an GameHost.</summary>
    internal static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            LeaveStartScene();

            // Ohne das stünde das Programm ohne Fokus ganz still und könnte die Pause nicht zeigen.
            Application.runInBackground = true;
            var root = new GameObject("NEON FROST");
            root.AddComponent<AudioListener>();
            GameHost host = root.AddComponent<GameHost>();
            var arguments = new HostArguments(Environment.GetCommandLineArgs());
            AudioListener.pause = false;
            AudioListener.volume = arguments.IsUnattended ? 0f : 1f;
            try
            {
                Build(host, arguments);
                Debug.Log("LADEZEIT: " + Time.realtimeSinceStartupAsDouble.ToString("0.0") + " s seit Programmstart");
            }
            catch (Exception error)
            {
                host.Fail("Das Spiel konnte nicht starten.", error.ToString(), arguments.IsUnattended);
            }
        }

        // Kameras und Lichter der geöffneten Szene würden mitzeichnen; darum läuft das Spiel in einer eigenen, leeren.
        private static void LeaveStartScene()
        {
            Scene own = SceneManager.CreateScene("NEON FROST");
            SceneManager.SetActiveScene(own);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != own)
                {
                    SceneManager.UnloadSceneAsync(scene);
                }
            }
        }

        private static void Build(GameHost host, HostArguments arguments)
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            {
                host.Fail("Das Projekt ist noch nicht eingerichtet.",
                    "In Unity: Menü NEON FROST > Projekt einrichten, danach neu starten.", arguments.IsUnattended);
                return;
            }

            var folder = new ContentFolder(arguments.ContentPath, Application.isEditor, Application.dataPath,
                Application.streamingAssetsPath);
            var source = new DirectoryContentSource(folder.Root);
            ContentLoadResult loaded = ContentLoader.Load(source);
            if (!loaded.IsLoaded)
            {
                host.Fail("Die Inhalte haben " + loaded.Problems.Count + " Fehler.", loaded.Problems.Format(), arguments.IsUnattended);
                return;
            }

            // Jeder Programmstart würfelt neu; -seed ersetzt die Zahl.
            var start = new StartOptions
            {
                Seed = (ulong)DateTime.UtcNow.Ticks, Version = Application.version,
                CountsInProfile = !arguments.IsTrial && arguments.ContentPath == null
            };
            IReadOnlyList<string> problems = arguments.Apply(start, loaded.Db);
            if (problems.Count > 0)
            {
                host.Fail("Ein Startparameter stimmt nicht.", string.Join("\n", problems), arguments.IsUnattended);
                return;
            }

            Transform root = host.transform;
            var frame = new FrameRenderer(root, new SpriteStore(loaded.Db.Sprites, source), new HostMaterials(),
                loaded.Db.Tuning.Scene.Sky);
            if (arguments.PictureFolder != null)
            {
                host.Begin(new PictureTest(root, frame, source, loaded.Db, arguments.PictureFolder, arguments.PictureScene));
                return;
            }

            var saves = new SaveFiles(Application.persistentDataPath, arguments.IsTrial || arguments.ContentPath != null,
                Debug.LogError);
            var app = new GameApp(loaded.Db, saves, null, start);
            if (arguments.Windowed && !app.Settings.IsWindow)
            {
                app.Settings.ToggleWindow();
            }

            // Ohne Fenster kennt Unity keinen Monitor; dann bleibt jede Auflösung in der Liste.
            if (Display.main.systemWidth > 0)
            {
                app.Settings.FitMonitor(Display.main.systemWidth, Display.main.systemHeight);
            }

            var sound = new AudioPlayer(root, loaded.Db, folder);
            host.Begin(app, frame, sound, new DisplaySettings(arguments.UsesVSync), arguments.IsSelfTest);
        }
    }
}
