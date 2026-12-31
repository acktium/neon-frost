using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Nennt, was ein Bildschirm vom AppFlow will.</summary>
    public enum FlowStep
    {
        None,

        /// <summary>Zurück zu dem, was darunter liegt.</summary>
        Close,
        ContinueRun,
        NewRun,

        /// <summary>Heldenwahl fertig: Klassen stehen im SelectScreen.</summary>
        StartRun,

        /// <summary>Vorspann gelesen oder übersprungen; jetzt beginnt der erste Lauf.</summary>
        EndIntro,
        Options,
        Controls,
        BindKeyboard,
        BindPad,
        RestartFloor,
        ToMenu,

        /// <summary>Neuer Lauf mit denselben Klassen und Geräten.</summary>
        PlayAgain,

        /// <summary>In der Rast wurde etwas entschieden; jetzt speichern.</summary>
        SaveRun,
        FinishRest,

        /// <summary>Die Fahrt im Aufzug ist zu Ende oder übersprungen; die nächste Etage beginnt.</summary>
        FinishRide,

        /// <summary>Auf der Spitze ist abgestimmt; das Ende folgt.</summary>
        EndRun,
        Quit,

        /// <summary>Profil über alle Läufe zeigen.</summary>
        Statistics,

        /// <summary>Im Titel fiel die geheime Tastenfolge.</summary>
        UnlockSecretClass
    }

    /// <summary>Trägt die Eingaben eines Bildes für einen Bildschirm.</summary>
    public readonly struct ScreenInput
    {
        public readonly InputMapper Mapper;

        /// <summary>Rohe Tasten, nur zum Umbelegen und für die Kennung der Gamepads.</summary>
        public readonly RawInput Raw;
        public readonly float DeltaSeconds;

        public ScreenInput(InputMapper mapper, RawInput raw, float deltaSeconds)
        {
            Mapper = mapper;
            Raw = raw;
            DeltaSeconds = deltaSeconds;
        }

        public MenuInput Shared => Mapper.SharedMenu;
    }

    /// <summary>Hält, was alle Bildschirme brauchen; AppFlow baut es einmal.</summary>
    public sealed class ScreenServices
    {
        public ScreenServices(ContentDb content, AppSettings settings, DeviceSeats seats, SpriteCatalog sprites)
        {
            Content = content;
            Settings = settings;
            Seats = seats;
            Texts = new UiTexts(content);
            Keys = new KeyNames(Texts, settings);
            Icons = new HudIcons(content, sprites);

            // Stadt und Lagerfeuer legen ihre Bilder nach Größe und Anker aus; beides muss vorher bekannt sein.
            sprites.Describe(content.Sprites);
            City = new CityBackdrop(new CityPictures(sprites), content.Tuning.Menu);
            Camp = new CampPictures(content, sprites);
            Lights = new SearchLights(sprites, content.Tuning.Menu.SearchLightSeconds);
        }

        public ContentDb Content { get; }
        public AppSettings Settings { get; }
        public DeviceSeats Seats { get; }
        public UiTexts Texts { get; }
        public KeyNames Keys { get; }
        public HudIcons Icons { get; }

        /// <summary>Die Stadt hinter den Menüs.</summary>
        public CityBackdrop City { get; }
        public CampPictures Camp { get; }

        /// <summary>Suchscheinwerfer im Titel.</summary>
        public SearchLights Lights { get; }

        /// <summary>Zeit in den Menüs; sie läuft über Bildschirme hinweg, damit Stadt und Schnee beim Wechsel nicht springen.</summary>
        public float Seconds { get; set; }

        /// <summary>Klänge der Oberfläche in diesem Bild (Kennungen aus sounds.json).</summary>
        public List<string> Sounds { get; } = new List<string>(4);

        /// <summary>Merkt den passenden Klang zu einem Menü-Ereignis vor.</summary>
        public void Play(MenuEventKind kind)
        {
            switch (kind)
            {
                case MenuEventKind.Moved:
                case MenuEventKind.Changed:
                    Sounds.Add("ui_move");
                    break;
                case MenuEventKind.Activated:
                    Sounds.Add("ui_select");
                    break;
                case MenuEventKind.Back:
                    Sounds.Add("ui_back");
                    break;
                case MenuEventKind.Denied:
                    Sounds.Add("deny");
                    break;
            }
        }
    }

    /// <summary>
    /// Basis aller Bildschirme. Ein neuer Bildschirm übergeht Eingaben einen Moment lang, damit derselbe Druck, der ihn
    /// öffnete, nicht gleich etwas auslöst.
    /// </summary>
    public abstract class Screen
    {
        /// <summary>Übliche Sperre nach dem Öffnen.</summary>
        protected const float ShortLockSeconds = 0.15f;

        private readonly float _lockSeconds;

        protected Screen(ScreenServices services, float lockSeconds = ShortLockSeconds)
        {
            Services = services;
            _lockSeconds = lockSeconds;
        }

        protected ScreenServices Services { get; }

        /// <summary>Sekunden, seit dieser Bildschirm offen ist.</summary>
        protected float Age { get; private set; }

        public FlowStep Update(in ScreenInput input)
        {
            Age += input.DeltaSeconds;
            Services.Seconds += input.DeltaSeconds;
            return Age < _lockSeconds ? FlowStep.None : Step(input);
        }

        public abstract void Paint(List<UiItem> ui);

        /// <summary>Wertet die Eingaben eines Bildes aus.</summary>
        protected abstract FlowStep Step(in ScreenInput input);
    }
}
