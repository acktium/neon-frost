using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Führt die letzte Entscheidung auf der Spitze des Turms: Die Brüder reden kurz über der dunklen Stadt, dann stimmen sie
    /// ab wie am Lagerfeuer (RestQuestion). Danach folgt das Ende.
    /// </summary>
    public sealed class SummitScreen : Screen
    {
        private const float LockSeconds = 0.4f;
        private const float RoofTop = 634f;
        private const float FeetY = 650f;
        private const float FigureZoom = 2f;
        private const float RowHeight = 40f;

        private readonly GameSession _session;
        private readonly Dialogue _talk;
        private readonly RestQuestion _question;
        private readonly SpriteRef[] _figures = new SpriteRef[DeviceSeats.BrotherCount];
        private readonly string _title;
        private readonly string _skipHint;
        private float _askAge;

        public SummitScreen(ScreenServices services, GameSession session) : base(services)
        {
            _session = session;
            _talk = new Dialogue(services.Texts.All("dialogs.summit"), services.Content.Tuning.Menu);
            _question = new RestQuestion(services, session, CampfirePreview.QuestionOf(session));
            _title = services.Texts.Get("menu.summit_title");
            _skipHint = ScreenArt.SkipHint(services);
            for (int i = 0; i < _figures.Length; i++)
            {
                BrotherLoadout loadout = session.Run.LoadoutOf((BrotherId)i);
                if (loadout != null)
                {
                    _figures[i] = services.Camp.Figure(i, loadout.Class, looksRight: i == 0);
                }
            }
        }

        public override void Paint(List<UiItem> ui)
        {
            var look = new CityLook { Seconds = Services.Seconds, Lit = CityDawn.FirstLight, HidesTower = true };
            Services.City.PaintWithSnow(ui, look, (byte)(_talk.IsDone ? 110 : 70));
            PaintRoof(ui);
            ScreenArt.Title(ui, _title);
            if (_talk.IsDone)
            {
                _question.Paint(ui);
                ScreenArt.Footer(ui, Services.Texts.Get("campfire.core_ending"), HudStyle.Amber);
                return;
            }

            _talk.Paint(ui, new RectF(140f, 200f, 1000f, 240f), RowHeight);
            ScreenArt.Footer(ui, _skipHint, HudStyle.Dim);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (!_talk.IsDone)
            {
                _talk.Update(input.Shared, input.DeltaSeconds);
                return FlowStep.None;
            }

            // Der Druck, der das Gespräch schloss, soll nicht schon abstimmen.
            _askAge += input.DeltaSeconds;
            return _askAge >= LockSeconds && _question.Update(input) ? FlowStep.EndRun : FlowStep.None;
        }

        // Die Kante des Dachs, auf dem die Brüder stehen; die Karten enden über ihren Köpfen.
        private void PaintRoof(List<UiItem> ui)
        {
            ui.Add(UiItem.Panel(new RectF(0f, RoofTop, ViewPlan.LogicalWidth, ViewPlan.LogicalHeight - RoofTop), new Rgba(14, 18, 34)));
            ui.Add(UiItem.Panel(new RectF(0f, RoofTop, ViewPlan.LogicalWidth, 3f), new Rgba(196, 210, 236)));
            Vec2 size = Services.Camp.FigureSize * FigureZoom;
            for (int i = 0; i < _figures.Length; i++)
            {
                if (!_figures[i].Exists)
                {
                    continue;
                }

                float breath = MathF.Round(MathF.Sin(Services.Seconds * 1.6f + i * 1.7f) * 1.5f);
                float x = ViewPlan.LogicalWidth * 0.5f + (i == 0 ? -50f : 50f);
                ui.Add(UiItem.Sprite(RectF.FromCenter(new Vec2(x, FeetY), 76f, 19f), Services.Camp.Shadow, Rgba.White));
                ui.Add(UiItem.Sprite(new RectF(x - size.X * 0.5f, FeetY + 4f * FigureZoom - size.Y + breath, size.X, size.Y), _figures[i],
                    Rgba.White));
            }
        }
    }
}
