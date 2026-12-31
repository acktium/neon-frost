using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Bedient das ganze Spiel wie zwei Brüder: Tasten tippen, Gamepad anstecken, Zeit vergehen lassen.</summary>
    internal sealed class AppDriver
    {
        public const int PadId = 7;
        private const float Frame60 = 1f / 60f;

        public AppDriver(ISaveStore saves = null, StartOptions start = null, bool hasPad = true, ContentDb content = null)
        {
            Saves = saves ?? new MemorySaveStore();
            Raw = new RawInput { MouseLogical = new Vec2(30f, 30f) };
            SetPad(hasPad);
            App = new GameApp(content ?? TestContent.Db, Saves, null, start ?? new StartOptions { Seed = 5 });
            Wait(0.2f);
        }

        public ISaveStore Saves { get; }
        public RawInput Raw { get; }
        public GameApp App { get; }
        public GameSession Session => App.Session;

        /// <summary>Alle Klänge seit dem Start, in Reihenfolge.</summary>
        public List<string> Sounds { get; } = new List<string>();

        public IEnumerable<string> Texts => App.Frame.Ui.Where(item => item.Kind == UiKind.Text).Select(item => item.Content);

        public void SetPad(bool isConnected)
        {
            Raw.Pad(0).Connected = isConnected;
            Raw.Pad(0).DeviceId = PadId;
        }

        public void Wait(float seconds)
        {
            for (float left = seconds; left > 0f; left -= Frame60)
            {
                Frame();
            }
        }

        public void Frame()
        {
            App.Update(Raw, Frame60);
            Sounds.AddRange(App.Audio.Sounds.Select(sound => sound.Sound));
        }

        /// <summary>Drückt eine Taste zwei Bilder lang und lässt danach kurz Zeit.</summary>
        public void Tap(GameKey key)
        {
            Raw.Keys.Set(key, true);
            Wait(0.03f);
            Raw.Keys.Set(key, false);
            Wait(0.2f);
        }

        public void Tap(PadButtons button)
        {
            Raw.Pad(0).Buttons = button;
            Wait(0.03f);
            Raw.Pad(0).Buttons = PadButtons.None;
            Wait(0.2f);
        }

        /// <summary>Wählt im Menü mit der Tastatur die Zeile mit dieser Nummer, von oben gezählt.</summary>
        public void Choose(int row)
        {
            for (int i = 0; i < row; i++)
            {
                Tap(GameKey.Down);
            }

            Tap(GameKey.Enter);
        }

        /// <summary>Überspringt den Vorspann, falls er gerade läuft; er kommt nur vor dem ersten Lauf eines Profils.</summary>
        public void SkipIntro()
        {
            if (App.Screen is IntroScreen)
            {
                Tap(GameKey.Escape);
            }
        }

        /// <summary>
        /// Vom Titel ohne Spielstand in die Partie: Kai an der Tastatur, Milo am Gamepad. Vorspann übersprungen.
        /// </summary>
        public void StartRun()
        {
            Tap(GameKey.Enter);
            Tap(GameKey.Enter);
            Tap(PadButtons.A);
            Tap(GameKey.Enter);
            Tap(PadButtons.A);
            Wait(TestContent.Real.Tuning.Menu.StartHoldSeconds + 0.2f);
            SkipIntro();
        }

        /// <summary>Beide einigen sich am Feuer auf die erste Antwort; danach sind die Implantate an der Reihe.</summary>
        public void AgreeAtTheFire()
        {
            Tap(GameKey.Enter);
            Tap(PadButtons.A);
            Wait(0.5f);
        }

        /// <summary>Überspringt das Gespräch auf der Spitze; beide wählen die linke Karte.</summary>
        public void VoteOnTheSummit()
        {
            Tap(GameKey.Escape);
            Wait(0.5f);
            AgreeAtTheFire();
        }

        public bool Shows(string text)
        {
            return Texts.Any(shown => shown.Contains(text));
        }
    }
}
