using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Audio;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Feedback;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Log;
using NeonFrost.Presentation.World;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Ist der eine Einstieg in das Spiel, für Unity ebenso wie für Tests und Vorschau. Je Bild ein Update; danach stehen
    /// in Frame, Audio und Rumble fertige Listen, die bis zum nächsten Update gelten.
    /// </summary>
    public sealed class GameApp
    {
        private const string ZoomOption = "zoom";

        private readonly StepClock _clock = new StepClock();
        private readonly List<SimEvent> _events = new List<SimEvent>(64);
        private readonly CommandLatch[] _latches = { new CommandLatch(), new CommandLatch() };
        private readonly SplitOptions _splitOptions = new SplitOptions();
        private readonly CameraRules _cameraRules;
        private readonly InputOptions _inputOptions = new InputOptions();
        private readonly ContentDb _content;
        private readonly InputMapper _input;
        private readonly AppFlow _flow;
        private readonly CameraDirector _camera;
        private readonly PlanBuilder _plan;
        private readonly AudioDirector _audioDirector;
        private readonly FeedbackDirector _feedback;
        private readonly SessionLog _log;
        private FloorState _shownFloor;
        private int _seenSettings;
        private bool _hasSeats;
        private float _zoom;

        /// <param name="settings">Null: aus saves gelesen, sonst Vorgaben.</param>
        public GameApp(ContentDb content, ISaveStore saves, AppSettings settings = null, StartOptions start = null)
        {
            Settings = settings ?? ReadSettings(content, saves);
            StartOptions = start ?? new StartOptions();
            Sprites = BuildCatalog(content);
            _content = content;
            _input = new InputMapper(_inputOptions);

            // Menüs vergeben die Sitzplätze und zeichnen Bilder; darum bekommt AppFlow Seats und Sprites.
            _flow = new AppFlow(content, saves, Settings, StartOptions, Seats, Sprites);

            // Regeln kommen aus Content statt aus Vorgaben im Code; der FeedbackDirector füttert die Effekte.
            _cameraRules = TunedRules.Camera(content);
            _camera = new CameraDirector(_cameraRules, new SplitDirector(TunedRules.Split(content)));
            TunedRules.Apply(content, _camera.Shake);
            _plan = new PlanBuilder(content, Sprites);
            _audioDirector = new AudioDirector(content);
            _feedback = new FeedbackDirector(content, _plan);

            // Vorschau und Prüfläufe ohne Menüs sind keine Partien; sie sollen die Protokolle der Brüder nicht verdrängen.
            _log = new SessionLog(StartOptions.SkipsMenus ? new MemorySaveStore() : saves);
            ApplySettings();
        }

        public AppSettings Settings { get; }
        public StartOptions StartOptions { get; }

        /// <summary>Alle Bilder in der Reihenfolge von sprites.json; SpriteRef.Index zählt hierin.</summary>
        public SpriteCatalog Sprites { get; }

        /// <summary>Wer welches Gerät hat.</summary>
        public DeviceSeats Seats { get; } = new DeviceSeats();

        public GameSession Session => _flow.Session;
        public FramePlan Frame { get; } = new FramePlan();
        public AudioPlan Audio { get; } = new AudioPlan();
        public RumblePlan Rumble { get; } = new RumblePlan();
        public bool QuitRequested => _flow.QuitRequested;

        /// <summary>
        /// Der Host ruft das einmal, bevor das Programm endet, auch wenn jemand das Fenster schließt: Was seit der letzten
        /// Buchung geschah, kommt noch in die Statistik über alle Läufe, und das Protokoll schließt die Ebene ab.
        /// </summary>
        public void BookProfile()
        {
            _flow.BookProfile();
            _log.Rest(null);
        }

        // Der Host muss wissen, wann er die Maus fängt und den Zeiger versteckt.
        /// <summary>Wahr, solange gespielt wird: Zeiger verstecken und im Fenster halten. Sonst frei und sichtbar.</summary>
        public bool CapturesPointer => _flow.RunsFloor;

        /// <summary>Oberster Bildschirm oder null, solange gespielt wird.</summary>
        public Menu.Screens.Screen Screen => _flow.Top;

        /// <summary>
        /// Rechnet ein Bild: Eingaben lesen, 0 bis 4 Kernschritte, Kamera, dann die drei Pläne füllen.
        /// Jede Druckkante erreicht genau einen Schritt, auch wenn in diesem Bild keiner fällig ist.
        /// </summary>
        public void Update(in RawInput input, float realDeltaSeconds)
        {
            ReadInput(input, realDeltaSeconds);
            GameSession before = _flow.Session;
            _flow.Update(_input, input, LostDevice(input), realDeltaSeconds);
            _events.Clear();
            if (_flow.RunsFloor && before == _flow.Session)
            {
                _log.NoteFrame(realDeltaSeconds);
                RunSteps(_clock.Advance(realDeltaSeconds));
            }
            else
            {
                // Was in Menüs gedrückt wurde, soll danach niemanden rollen lassen.
                _clock.Reset();
                _latches[0].Clear();
                _latches[1].Clear();
                _log.Rest(_flow.Session);
            }

            FillPlans(realDeltaSeconds);
        }

        private static AppSettings ReadSettings(ContentDb content, ISaveStore saves)
        {
            var settings = new AppSettings(content);
            if (saves.TryLoad(SaveNames.Settings, out string text))
            {
                settings.Read(text, new List<string>());
            }

            return settings;
        }

        private static SpriteCatalog BuildCatalog(ContentDb content)
        {
            var catalog = new SpriteCatalog();
            foreach (Core.Defs.Assets.SpriteDef sprite in content.Sprites.Sprites)
            {
                catalog.Add(sprite.Id);
            }

            return catalog;
        }

        private void ReadInput(RawInput raw, float realDeltaSeconds)
        {
            if (!_hasSeats)
            {
                Seats.AssignDefaults(raw, StartOptions.KeyboardBrother);
                _hasSeats = true;
            }

            Seats.Update(raw);
            _input.Update(raw, Seats, Settings.Bindings, realDeltaSeconds);
            for (int i = 0; i < _latches.Length; i++)
            {
                // Gezielt wird mit dem Bild, das der Spieler beim Klicken sah: dem vorigen.
                _latches[i].Collect(_input.Brother(i), Frame.ViewOf(i));
            }

            // Die Taste ändert die Option selbst: So bleibt der Zoom gespeichert, und keine andere Einstellung wirft ihn zurück.
            if (_flow.RunsFloor && (_input.ZoomStep != 0 || _input.ZoomCycle))
            {
                Settings.SetNearest(ZoomOption,
                    _input.ZoomCycle ? _cameraRules.CycleZoom(_zoom) : _cameraRules.StepZoom(_zoom, _input.ZoomStep));
            }

            if (_input.TogglesWindow)
            {
                Settings.ToggleWindow();
            }

            if (_seenSettings != Settings.Version)
            {
                ApplySettings();
            }
        }

        private void ApplySettings()
        {
            _seenSettings = Settings.Version;
            Settings.Apply(_splitOptions);

            // Schwellen der Eingabe aus tuning/input.json, Totzone aus den Optionen.
            SettingsInput.Apply(_content, Settings, _inputOptions);
            _zoom = Settings.Value(ZoomOption);
            Session?.Execute(RunCommand.SetOptions(Settings.ToRunOptions()));
        }

        private bool LostDevice(RawInput raw)
        {
            return !raw.Focused || Seats.LostThisFrame(0) || Seats.LostThisFrame(1);
        }

        private void RunSteps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                FloorState floor = Session.Floor;
                IReadOnlyList<SimEvent> happened = Session.Step(new TickInput(_latches[0].Take(), _latches[1].Take()));
                _events.AddRange(happened);
                _log.NoteStep(Session, floor, happened);
                if (Session.Phase != SessionPhase.Floor || Session.Floor != floor)
                {
                    _flow.OnPhaseChanged();
                    return;
                }
            }
        }

        private void FillPlans(float realDeltaSeconds)
        {
            Frame.Clear();
            Audio.Clear();
            Rumble.Clear();
            FloorState floor = Session?.Floor;
            if (floor != null && floor.Players.Count > 0)
            {
                if (floor != _shownFloor)
                {
                    _shownFloor = floor;
                    Session.Prepare();
                    _camera.Reset();
                }

                // Vibration und Blitz enden in echter Zeit, auch in der Pause.
                _feedback.Apply(_events, floor, Settings, Seats, _camera.Shake, Rumble, realDeltaSeconds);
                _camera.Update(CameraInputOf(floor), _splitOptions, realDeltaSeconds);
                _camera.Fill(Frame);
                _log.IsSplit = Frame.ViewCount > 1;
                _plan.Build(Frame, floor, _clock.Alpha);
            }

            // Ton und HUD brauchen Ereignisse und echte Zeit; Musik und Menüklänge gibt es auch ohne Ebene.
            _audioDirector.Fill(Audio, new AudioInput
            {
                Events = _events, Floor = floor, Scene = _flow.Scene, Ending = Session?.Run.Ending,
                UiSounds = _flow.UiSounds, DeltaSeconds = realDeltaSeconds,
                IsPaused = _flow.IsPaused
            }, Settings);
            _flow.Paint(Frame, _events, realDeltaSeconds);
        }

        private CameraInput CameraInputOf(FloorState floor)
        {
            Player first = floor.PlayerOf(BrotherId.Big) ?? floor.Players[0];
            Player second = floor.PlayerOf(BrotherId.Small) ?? first;
            bool isBossFight = false;
            foreach (Npc npc in floor.Npcs)
            {
                isBossFight |= npc.IsBoss && npc.Brain.Mood == NpcMood.Combat;
            }

            return new CameraInput
            {
                First = SubjectOf(first), Second = SubjectOf(second), BossFight = isBossFight, ChosenZoom = _zoom,
                MapBounds = PlanBuilder.CameraBounds(floor.Map)
            };
        }

        private CameraSubject SubjectOf(Player player)
        {
            return new CameraSubject
            {
                Position = Vec2.Lerp(player.PrevPos, player.Pos, _clock.Alpha), Velocity = player.Velocity,
                AimDirection = player.Facing
            };
        }
    }
}
