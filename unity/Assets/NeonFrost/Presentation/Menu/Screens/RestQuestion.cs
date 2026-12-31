using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Stellt in der Rast und auf der Spitze die eine Frage an beide Brüder. Jeder wählt an seinem Gerät zwischen zwei Karten.
    /// Sind sie sich einig,
    /// gilt es sofort; sonst bleibt Zeit zum Umentscheiden, danach gilt die linke Karte. Fehlt ein Gerät, entscheidet der andere.
    /// </summary>
    internal sealed class RestQuestion
    {
        private const int Undecided = -1;
        private const float CardWidth = 560f;
        // Die Karten enden über den Köpfen der Brüder: Wer entscheidet, sieht sie am Feuer sitzen.
        private const float CardTop = 178f;
        private const float CardHeight = 330f;
        private const float LineHeight = 28f;

        private readonly ScreenServices _services;
        private readonly GameSession _session;
        private readonly CampfireQuestionDef _question;
        private readonly List<string>[] _effects = new List<string>[2];
        private readonly TextBlock[] _titles = { new TextBlock(), new TextBlock() };
        private readonly int[] _cursor = new int[DeviceSeats.BrotherCount];
        private readonly int[] _votes = { Undecided, Undecided };
        private float _quarrelLeft;

        public RestQuestion(ScreenServices services, GameSession session, CampfireQuestionDef question)
        {
            _services = services;
            _session = session;
            _question = question;
            for (int i = 0; i < _effects.Length; i++)
            {
                _effects[i] = CampfireEffectText.Of(services.Texts, session, question, i);
            }
        }

        /// <summary>Wahr in dem Bild, in dem die Antwort feststeht; sie ist dann verbucht.</summary>
        public bool Update(in ScreenInput input)
        {
            int before = _votes[0] * 10 + _votes[1];
            for (int i = 0; i < _votes.Length; i++)
            {
                if (HasVoice(i))
                {
                    Vote(i, input.Mapper.MenuOf(i));
                }
            }

            // Hat niemand sein Gerät, entscheidet, was gerade da ist; sonst bliebe die Frage stehen.
            if (!HasVoice(0) && !HasVoice(1))
            {
                Vote(0, input.Shared);
                _votes[1] = _votes[0];
            }

            // Fehlt ein Gerät, zählt die Stimme des anderen für beide.
            int big = _votes[HasVoice(0) ? 0 : 1];
            int small = _votes[HasVoice(1) ? 1 : 0];
            if (big == Undecided || small == Undecided)
            {
                return false;
            }

            bool hasChanged = before != _votes[0] * 10 + _votes[1];
            _quarrelLeft = hasChanged ? _services.Content.Tuning.Campfire.QuarrelSeconds : _quarrelLeft - input.DeltaSeconds;
            if (big != small && _quarrelLeft > 0f || !_session.Execute(RunCommand.Decide(big, small)).IsDone)
            {
                return false;
            }

            _services.Sounds.Add("powerup");
            return true;
        }

        public void Paint(List<UiItem> ui)
        {
            UiTexts texts = _services.Texts;
            NeonFrame.Box(ui, _services.Icons, new RectF(60f, 82f, 1160f, 90f), HudStyle.Amber);
            ui.Add(TextFit.Line(new RectF(80f, 84f, 1120f, 30f), texts.Get("campfire.title"), HudStyle.BigFont, HudStyle.Amber,
                UiAlign.Center));
            ui.Add(TextFit.Line(new RectF(80f, 114f, 1120f, 28f), texts.Get("campfire." + _question.Id), HudStyle.NormalFont + 1f,
                HudStyle.Text, UiAlign.Center));
            ui.Add(TextFit.Line(new RectF(80f, 142f, 1120f, 28f), Status(), HudStyle.NormalFont, HudStyle.Cyan, UiAlign.Center));
            for (int i = 0; i < _effects.Length; i++)
            {
                PaintCard(ui, i, new RectF(60f + i * (CardWidth + 40f), CardTop, CardWidth, CardHeight));
            }
        }

        private void Vote(int brother, in MenuInput input)
        {
            int before = _cursor[brother];
            _cursor[brother] = input.Has(MenuButtons.Left) ? 0 : input.Has(MenuButtons.Right) ? 1 : before;
            int pointed = input.HasPointer && (input.PointerMoved || input.PointerClicked) ? CardAt(input.Pointer) : Undecided;
            _cursor[brother] = pointed == Undecided ? _cursor[brother] : pointed;
            if (_cursor[brother] != before)
            {
                _services.Play(MenuEventKind.Moved);
            }

            if (input.Has(MenuButtons.Back) && _votes[brother] != Undecided)
            {
                _votes[brother] = Undecided;
                _services.Play(MenuEventKind.Back);
            }
            else if (input.Has(MenuButtons.Confirm) || input.PointerClicked && pointed != Undecided)
            {
                _votes[brother] = _cursor[brother];
                _services.Play(MenuEventKind.Activated);
            }
        }

        // Eine Stimme hat, wer mitspielt und ein Gerät in der Hand hält.
        private bool HasVoice(int brother)
        {
            return _session.Run.LoadoutOf((BrotherId)brother) != null && _services.Seats.IsConnected(brother);
        }

        private string Status()
        {
            UiTexts texts = _services.Texts;
            if (!HasVoice(0) || !HasVoice(1))
            {
                return texts.Get("campfire.alone");
            }

            return _votes[0] == Undecided && _votes[1] == Undecided ? texts.Get("campfire.vote")
                : _votes[0] != Undecided && _votes[1] != Undecided ? texts.Fill("campfire.disagree", (int)MathF.Ceiling(_quarrelLeft))
                : texts.Fill("campfire.wait", "name", texts.Get(HudStyle.NameKey(_votes[0] == Undecided ? 0 : 1)));
        }

        private void PaintCard(List<UiItem> ui, int answer, RectF card)
        {
            UiTexts texts = _services.Texts;
            NeonFrame.Box(ui, _services.Icons, card, AccentOf(answer));
            string title = texts.Get("campfire." + _question.Id + (answer == 0 ? "_first" : "_second"));
            _titles[answer].Paint(ui, title, new RectF(card.X + 20f, card.Y + 12f, card.Width - 40f, 60f), HudStyle.BigFont - 2f,
                HudStyle.Text);
            float top = card.Y + 84f;
            foreach (string effect in _effects[answer])
            {
                ui.Add(TextFit.Line(new RectF(card.X + 20f, top, card.Width - 40f, LineHeight), effect, HudStyle.NormalFont,
                    HudStyle.Amber));
                top += LineHeight;
            }

            for (int i = 0; i < _votes.Length; i++)
            {
                if (HasVoice(i) && _cursor[i] == answer)
                {
                    PaintVoice(ui, i, new RectF(card.X + 20f + i * 265f, card.Bottom - 48f, 255f, 36f), _votes[i] == answer);
                }
            }

            // Wer schon gestimmt hat und gerade die andere Karte ansieht, behält seine Stimme sichtbar.
            for (int i = 0; i < _votes.Length; i++)
            {
                if (HasVoice(i) && _votes[i] == answer && _cursor[i] != answer)
                {
                    PaintVoice(ui, i, new RectF(card.X + 20f + i * 265f, card.Bottom - 48f, 255f, 36f), hasVoted: true);
                }
            }
        }

        private void PaintVoice(List<UiItem> ui, int brother, RectF place, bool hasVoted)
        {
            UiTexts texts = _services.Texts;
            bool isPad = _services.Seats.Device(brother) == SeatDevice.Gamepad;
            InputSource confirm = isPad ? InputSource.Of(PadButtons.A) : InputSource.Of(GameKey.Enter);
            string name = texts.Get(HudStyle.NameKey(brother));
            string text = hasVoted ? texts.Fill("campfire.voted", "name", name)
                : texts.Fill("campfire.choose", "name", name, "key", _services.Keys.Of(confirm));
            ui.Add(UiItem.Panel(place, HudStyle.BarBack));
            ui.Add(UiItem.Panel(new RectF(place.X, place.Y, 4f, place.Height), HudStyle.OfBrother(brother)));
            ui.Add(TextFit.Line(new RectF(place.X + 12f, place.Y, place.Width - 18f, place.Height), text, HudStyle.NormalFont,
                hasVoted ? HudStyle.Good : HudStyle.Dim));
        }

        // Der Rahmen trägt die Farbe dessen, der gerade auf die Karte zeigt; zeigen beide darauf, ist er golden.
        private Rgba AccentOf(int answer)
        {
            bool isBig = HasVoice(0) && _cursor[0] == answer;
            bool isSmall = HasVoice(1) && _cursor[1] == answer;
            return isBig && isSmall ? HudStyle.Amber : isBig ? HudStyle.OfBrother(0) : isSmall ? HudStyle.OfBrother(1) : HudStyle.Dim;
        }

        private static int CardAt(Vec2 pointer)
        {
            bool isInRow = pointer.Y >= CardTop && pointer.Y <= CardTop + CardHeight;
            return !isInRow ? Undecided : pointer.X >= 60f && pointer.X <= 60f + CardWidth ? 0
                : pointer.X >= 100f + CardWidth && pointer.X <= 100f + 2f * CardWidth ? 1 : Undecided;
        }
    }
}
