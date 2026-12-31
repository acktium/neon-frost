using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Audio;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NeonFrost.Presentation.Menu.Screens;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Entscheidet, was gerade läuft: Titel, Heldenwahl, Partie, Pause, Rast oder Ende, und hält die GameSession. Die
    /// Bildschirme liegen als Stapel über der Partie; ist er leer, wird gespielt.
    /// </summary>
    public sealed class AppFlow
    {
        private readonly ContentDb _content;
        private readonly StartOptions _start;
        private readonly AppSettings _settings;
        private readonly AppFlowSaves _saves;
        private readonly ProfileBook _book;
        private readonly ScreenServices _services;
        private readonly SideScreens _sides;
        private readonly HudPainter _hud;
        private readonly List<Screen> _screens = new List<Screen>();
        private string _bigClass;
        private string _smallClass;
        private ulong _runCount;
        private int _pauseCount;
        private int _savedSettings;
        private bool _justResumed;
        private bool _zoomChanged;
        private bool _mustWarn;
        private bool _hasSeenIntro;
        private MenuInput _keyboard;

        public AppFlow(ContentDb content, ISaveStore saves, AppSettings settings, StartOptions start, DeviceSeats seats,
            SpriteCatalog sprites)
        {
            _content = content;
            _settings = settings;
            _start = start;
            _saves = new AppFlowSaves(content, saves);
            _book = new ProfileBook(saves, start.CountsInProfile && !start.SkipsMenus && string.IsNullOrEmpty(start.Level));
            settings.NoteWins(_book.Profile.Wins);
            _savedSettings = settings.Version;
            _bigClass = start.BigClass;
            _smallClass = start.SmallClass;
            _services = new ScreenServices(content, settings, seats, sprites);
            _sides = new SideScreens(_services, _book);
            _hud = new HudPainter(content, _services.Icons, _services.Texts, _services.Keys, settings);
            if (start.SkipsMenus)
            {
                StartRun(start.StartFloor, start.Level, start.StartStage);
            }
            else
            {
                ShowTitle();
            }
        }

        /// <summary>Laufende oder zuletzt gespielte Partie; null, solange nur Menüs zu sehen sind.</summary>
        public GameSession Session { get; private set; }

        public bool IsPaused => Session != null && Session.Phase == SessionPhase.Floor && _screens.Count > 0;

        /// <summary>Wahr, wenn GameApp jetzt Kernschritte rechnen soll. Im Bild des Weiterspielens noch nicht: Der Druck, der
        /// das Menü schloss, soll niemanden rollen lassen.</summary>
        public bool RunsFloor => Session != null && Session.Phase == SessionPhase.Floor && _screens.Count == 0 && !_justResumed;

        /// <summary>Wahr, sobald das Programm enden soll; der Host beendet es dann.</summary>
        public bool QuitRequested { get; private set; }

        /// <summary>Oberster Bildschirm oder null, solange gespielt wird.</summary>
        public Screen Top => _screens.Count > 0 ? _screens[_screens.Count - 1] : null;

        /// <summary>Klänge der Menüs in diesem Bild.</summary>
        public IReadOnlyList<string> UiSounds => _services.Sounds;

        public AudioScene Scene => Session == null ? AudioScene.Menu
            : Session.Phase == SessionPhase.Floor ? AudioScene.Floor
            : Session.Phase == SessionPhase.Rest ? AudioScene.Campfire
            : Session.Phase == SessionPhase.Elevator ? AudioScene.Elevator
            : Session.Phase == SessionPhase.Summit ? AudioScene.Summit
            : Session.Phase == SessionPhase.Victory ? AudioScene.Victory : AudioScene.GameOver;

        /// <summary>Je Bild einmal vor den Kernschritten.</summary>
        /// <param name="lostDevice">Ein Gamepad verschwand in diesem Bild, oder das Fenster verlor den Fokus.</param>
        public void Update(InputMapper input, RawInput raw, bool lostDevice, float realDeltaSeconds)
        {
            _services.Sounds.Clear();
            _justResumed = false;
            _keyboard = input.KeyboardMenu;
            _zoomChanged = input.ZoomStep != 0 || input.ZoomCycle;
            if (Top == null)
            {
                if (lostDevice || input.SharedMenu.Has(MenuButtons.Pause))
                {
                    Pause(lostDevice ? _sides.ReasonFor(raw) : null);
                }
            }
            else
            {
                Follow(Top.Update(new ScreenInput(input, raw, realDeltaSeconds)));
            }

            if (_savedSettings != _settings.Version)
            {
                _savedSettings = _settings.Version;
                Warn(_saves.WriteSettings(_settings));
            }
        }

        /// <summary>Je Bild einmal nach den Kernschritten, wenn sich Phase oder Ebene geändert hat.</summary>
        public void OnPhaseChanged()
        {
            SaveRun();
            _screens.Clear();
            if (Session.Phase == SessionPhase.Victory || Session.Phase == SessionPhase.GameOver)
            {
                RunRecords records = _book.End(Session, Session.Phase == SessionPhase.Victory);
                _settings.NoteWins(_book.Profile.Wins);
                _screens.Add(new EndScreen(_services, Session, _book.Profile, records));
            }
            else
            {
                ShowBreak();
            }
        }

        /// <summary>Verbucht den laufenden Lauf in der Statistik, etwa bevor das Programm endet.</summary>
        public void BookProfile()
        {
            if (Session != null)
            {
                _book.Book(Session);
            }
        }

        /// <summary>Zeichnet HUD und Menüs in plan.Ui; die Ansichten des Plans müssen schon feststehen.</summary>
        /// <param name="events">Ereignisse der Kernschritte dieses Bildes.</param>
        public void Paint(FramePlan plan, IReadOnlyList<SimEvent> events, float realDeltaSeconds)
        {
            if (Session?.Floor != null && Session.Phase == SessionPhase.Floor && Session.Floor.Players.Count > 0)
            {
                // Ein verbrauchter Klon-Chip steht sofort im Spielstand, damit Beenden und Fortsetzen ihn nicht zurückholt.
                if (AppFlowSaves.HasChipChange(events))
                {
                    SaveRun();
                }

                _hud.Paint(new HudInput
                {
                    Session = Session, Plan = plan, Seats = _services.Seats, Events = events, Pointer = _keyboard.Pointer,
                    HasPointer = _keyboard.HasPointer && _screens.Count == 0, ZoomChanged = _zoomChanged,
                    LeftBrother = _settings.Choice("seat") == "small" ? 1 : 0, DeltaSeconds = IsPaused ? 0f : realDeltaSeconds
                });
                if (_mustWarn)
                {
                    _hud.Toasts.Show(_services.Texts.Get("menu.save_failed"), 2);
                    _mustWarn = false;
                }
            }

            if (Top != null)
            {
                // Ein Menü steht allein da: Karte, Kästen und Schilder des Spiels schienen sonst durch.
                plan.Ui.Clear();
                Top.Paint(plan.Ui);
            }
        }

        private void Follow(FlowStep step)
        {
            Screen side = _sides.Open(step);
            if (side != null)
            {
                _screens.Add(side);
                return;
            }

            switch (step)
            {
                case FlowStep.Close:
                    Close();
                    break;
                case FlowStep.Quit:
                    QuitRequested = true;
                    break;
                case FlowStep.UnlockSecretClass:
                    Warn(_book.UnlockSecretClass());
                    break;
                default:
                    FollowRun(step);
                    break;
            }
        }

        private void FollowRun(FlowStep step)
        {
            switch (step)
            {
                case FlowStep.NewRun:
                    ShowSelect(isResuming: false);
                    break;
                case FlowStep.ContinueRun:
                    ShowSelect(isResuming: true);
                    break;
                case FlowStep.StartRun:
                    LeaveSelect((SelectScreen)Top);
                    break;
                case FlowStep.EndIntro:
                    StartRun(_start.StartFloor, _start.Level, _start.StartStage);
                    break;
                case FlowStep.PlayAgain:
                    StartRun(1, "", 0);
                    break;
                case FlowStep.RestartFloor:
                    SaveRun();
                    Resume(_saves.Read());
                    break;
                case FlowStep.ToMenu:
                    LeaveRun();
                    break;
                case FlowStep.SaveRun:
                    SaveRun();
                    break;
                case FlowStep.FinishRest:
                case FlowStep.FinishRide:
                    Session.Execute(step == FlowStep.FinishRest ? RunCommand.FinishRest() : RunCommand.FinishRide());
                    SaveRun();
                    BeginPlaying();
                    break;
                case FlowStep.EndRun:
                    OnPhaseChanged();
                    break;
            }
        }

        private void SaveRun()
        {
            Warn(_saves.Write(Session));
            Warn(_book.Book(Session));
        }

        // Wer geht, während nichts mehr rettet, hat den Lauf verloren; die Pause hat es vorher gesagt.
        private void LeaveRun()
        {
            bool isOver = Preview.LeaveCostOf(Session) == LeaveCost.RunEnds;
            bool isRunning = Session.Phase == SessionPhase.Floor || Session.Phase == SessionPhase.Rest;
            if (isRunning)
            {
                SaveRun();
            }

            if (isOver)
            {
                _book.End(Session, isWon: false);
            }

            Session = null;
            ShowTitle();
        }

        private void Close()
        {
            _screens.RemoveAt(_screens.Count - 1);
            if (_screens.Count > 0)
            {
                return;
            }

            if (Session == null)
            {
                ShowTitle();
            }
            else
            {
                BeginPlaying();
            }
        }

        private void ShowTitle()
        {
            _screens.Clear();
            SaveGame save = _saves.Read();
            string note = _saves.IsBroken ? _services.Texts.Get("menu.broken_save")
                : _saves.IsFromBackup ? _services.Texts.Get("menu.backup_save") : null;
            _screens.Add(new TitleScreen(_services, save, note, _start.Version));
        }

        private void ShowSelect(bool isResuming)
        {
            Session = null;
            _screens.Clear();
            SaveGame save = isResuming ? _saves.Read() : null;
            _screens.Add(new SelectScreen(_services, save, _bigClass, _smallClass, _start.KeyboardBrother,
                _book.Profile.HasSecretClass));
        }

        private void LeaveSelect(SelectScreen select)
        {
            if (select.IsResuming)
            {
                Resume(_saves.Read());
                if (Session != null)
                {
                    _book.Continue(Session);
                }

                return;
            }

            _bigClass = select.ClassOf(0);
            _smallClass = select.ClassOf(1);
            if (_book.Profile.RunsStarted == 0 && !_hasSeenIntro)
            {
                _hasSeenIntro = true;
                _screens.Clear();
                _screens.Add(new IntroScreen(_services));
                return;
            }

            StartRun(_start.StartFloor, _start.Level, _start.StartStage);
        }

        private void StartRun(int floor, string level, int stage)
        {
            // Jeder weitere Lauf bekommt eine andere, aber vorhersagbare Startzahl.
            ulong seed = _start.Seed + _runCount;
            _runCount++;
            Session = GameSession.StartRun(_content, new RunSetup(seed, _bigClass, _smallClass, _settings.ToRunOptions(), floor, level,
                _settings.HolidayLevel, stage, _settings.IsAlwaysWinter));
            Warn(_saves.Write(Session));
            Warn(_book.Begin(Session));
            BeginPlaying();
        }

        private void Resume(SaveGame save)
        {
            if (save == null)
            {
                Session = null;
                ShowTitle();
                return;
            }

            Session = GameSession.Resume(_content, save, _settings.ToRunOptions());
            BeginPlaying();
            ShowBreak();
        }

        // Rast, Aufzug und Spitze: Hier ruht die Ebene; läuft sie, geschieht nichts.
        private void ShowBreak()
        {
            switch (Session.Phase)
            {
                case SessionPhase.Rest:
                    _screens.Add(new RestScreen(_services, Session));
                    break;
                case SessionPhase.Elevator:
                    _screens.Add(new ElevatorScreen(_services, Session));
                    break;
                case SessionPhase.Summit:
                    _screens.Add(new SummitScreen(_services, Session));
                    break;
            }
        }

        private void BeginPlaying()
        {
            _screens.Clear();
            _justResumed = true;
        }

        private void Pause(string reason)
        {
            _screens.Add(new PauseScreen(_services, Session, reason, _pauseCount));
            _pauseCount++;
        }

        // Gezeigt wird erst nach dem HUD: Eine neue Ebene räumt dort alte Meldungen weg.
        private void Warn(bool isSaved)
        {
            _mustWarn |= !isSaved;
        }
    }
}
