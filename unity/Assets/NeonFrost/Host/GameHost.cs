using System;
using NeonFrost.Host.Diagnose;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Input;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>
    /// Enthält das einzige Update des Projekts: Geräte lesen, Spiel rechnen, Bild und Ton ausgeben. Wirft irgendetwas davon,
    /// hält das Spiel an und zeigt die Fehlerseite.
    /// </summary>
    internal sealed class GameHost : MonoBehaviour
    {
        private const int SelfTestFrames = 300;

        private readonly InputReader _input = new InputReader();
        private GameApp _app;
        private FrameRenderer _frame;
        private AudioPlayer _audio;
        private DisplaySettings _display;
        private ErrorScreen _error;
        private PictureTest _pictures;
        private bool _isSelfTest;
        private bool _hasLoggedError;
        private int _frames;

        /// <summary>Übergibt die fertigen Teile; davor tut Update nichts.</summary>
        public void Begin(GameApp app, FrameRenderer frame, AudioPlayer sound, DisplaySettings display, bool isSelfTest)
        {
            _app = app;
            _frame = frame;
            _audio = sound;
            _display = display;
            _isSelfTest = isSelfTest;
        }

        /// <summary>Statt des Spiels läuft der Bildtest und beendet danach das Programm.</summary>
        public void Begin(PictureTest pictures) => _pictures = pictures;

        /// <summary>Hält das Spiel an und zeigt die Meldung. Sitzt niemand davor, endet das Programm mit Fehlercode.</summary>
        public void Fail(string title, string details, bool isUnattended)
        {
            Debug.LogError(title + "\n" + details);
            _app = null;
            _pictures = null;
            InputReader.StopRumble();
            AudioListener.pause = true;
            _error = new ErrorScreen(transform, title, details);
            if (isUnattended)
            {
                Application.Quit(1);
            }
        }

        private void Awake() => Application.logMessageReceived += OnLog;

        // Fehler von Unity selbst (Shader, Ton, Speichern) werfen nichts; der Selbsttest soll trotzdem an ihnen scheitern.
        private void OnLog(string text, string stack, LogType type)
        {
            _hasLoggedError |= type != LogType.Log && type != LogType.Warning;
        }

        private void Update()
        {
            var frame = new ScreenFrame(Screen.width, Screen.height);
            if (_error != null)
            {
                _error.Fit(frame);
                if (InputReader.EscapePressed())
                {
                    Quit("");
                }

                return;
            }

            try
            {
                Run(frame);
            }
            catch (Exception error)
            {
                Fail("Das Spiel ist auf einen Fehler gestoßen und wurde angehalten.", error.ToString(),
                    _isSelfTest || _pictures != null);
            }
        }

        private void Run(in ScreenFrame frame)
        {
            if (_pictures != null && _pictures.Step())
            {
                Quit("BILDTEST");
            }

            if (_app == null)
            {
                return;
            }

            float delta = Time.unscaledDeltaTime;
            RawInput input = _input.Read(frame);

            // Ohne Fenster gibt es keinen Fokus; der Selbsttest soll trotzdem spielen und nicht pausieren.
            input.Focused |= _isSelfTest;
            _app.Update(input, delta);
            _display.Apply(_app.Settings);
            _frame.Apply(_app.Frame, frame);
            _audio.Apply(_app.Audio, delta);
            _input.Rumble(_app.Rumble);
            if (_isSelfTest && ++_frames >= SelfTestFrames)
            {
                Quit("SELBSTTEST");
            }
            else if (_app.QuitRequested)
            {
                Quit("");
            }
        }

        /// <param name="test">Name des Tests, der hier endet, oder leer.</param>
        private void Quit(string test)
        {
            BookOnce();
            Debug.Log(test.Length == 0 ? "Beendet." : test + (_hasLoggedError ? " GESCHEITERT: Fehlerzeilen weiter oben" : " OK"));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Kommt auch, wenn jemand das Fenster schließt.
        private void OnApplicationQuit() => BookOnce();

        private void BookOnce()
        {
            GameApp app = _app;
            _app = null;
            app?.BookProfile();
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            _frame?.Stop();
            InputReader.StopRumble();
        }
    }
}
