using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeigt das Ende eines Laufs: beim Sieg erst den Ausklang des Endes, dann die Statistik und wie es weitergeht.</summary>
    public sealed class EndScreen : Screen
    {
        private const float LockSeconds = 0.5f;
        private const float RowHeight = 36f;

        private readonly RectF _box;

        private const string AgainId = "again";
        private const string HeroesId = "heroes";
        private const string MenuId = "menu";

        private static readonly RectF EndingBox = new RectF(40f, 148f, 320f, 190f);

        // Beim Verlieren null, wie alles, was nur zu einem Ende gehört.
        private readonly EndingDef _ending;
        private readonly Dialogue _outro;
        private readonly SnowFall _snow;
        private readonly EndingLights _lights;
        private readonly string _seenLine;
        private readonly string _unlockLine;
        private readonly bool _isNewEnding;
        private readonly TextBlock _unlockBlock = new TextBlock();
        private readonly string _title;
        private readonly Rgba _color;
        private readonly MenuList _list;
        private readonly string _line;
        private readonly string _record;
        private readonly string _profileLine;
        private readonly List<Row> _statistics = new List<Row>();

        /// <param name="profile">Profil samt diesem Lauf.</param>
        /// <param name="records">Bestwerte, die dieser Lauf aufgestellt hat.</param>
        public EndScreen(ScreenServices services, GameSession session, PlayerProfile profile, RunRecords records)
            : base(services, LockSeconds)
        {
            _record = services.Texts.Get("menu.new_record");
            _profileLine = LineOf(services.Texts, profile);
            UiTexts texts = services.Texts;
            _ending = services.Content.Tuning.Endings.Find(session.Run.Ending);
            _color = _ending == null ? HudStyle.Danger : EndingLights.ColorOf(_ending);
            Season season = session.Floor == null ? Season.Winter : session.Floor.Season;
            _title = texts.Get(_ending == null ? texts.KeyOf("menu.over_title", season) : "endings." + _ending.Id + "_title");
            _line = _ending == null ? texts.Get(texts.KeyOf("menu.over_text", season), session.Run.Floor)
                : texts.Get("endings." + _ending.Id + "_line");
            if (_ending != null)
            {
                MenuTuning tuning = services.Content.Tuning.Menu;
                _outro = new Dialogue(texts.All("endings." + _ending.Id), tuning);
                _snow = new SnowFall(tuning, tuning.SnowFlakes, Rgba.White, _ending.SnowWindFactor);
                _lights = new EndingLights(services, _ending);
                _unlockLine = UnlockLine(profile);
                _seenLine = SeenEndings.Count(services, profile);
                _isNewEnding = profile.Endings.TryGetValue(_ending.Id, out int times) && times == 1;
            }

            var entries = new[]
            {
                MenuEntry.Action(AgainId, texts.Get("menu.again")), MenuEntry.Action(HeroesId, texts.Get("menu.new_heroes")),
                MenuEntry.Action(MenuId, texts.Get("menu.to_menu"))
            };
            _list = new MenuList(entries, new RectF(425f, 500f, 430f, 132f), ScreenArt.Style(services, HudStyle.Amber));
            CollectStatistics(session.Run, records);
            _box = new RectF(390f, 148f, 500f, 28f + _statistics.Count * RowHeight);
        }

        public override void Paint(List<UiItem> ui)
        {
            if (_ending != null)
            {
                CityDawn.Paint(ui, Services, _ending, _snow, Age, (byte)(_outro.IsDone ? 150 : 90));
                _lights.Paint(ui, Age);
                if (!_outro.IsDone)
                {
                    _outro.Paint(ui, new RectF(140f, 200f, 1000f, 300f));
                    return;
                }

                PaintEnding(ui);
            }
            else
            {
                // Dieselbe Stadt wie im Titel, aber dunkel und rötlich: Heute gehen die Lichter nicht an.
                ScreenArt.Backdrop(ui, Services, 120);
                ui.Add(UiItem.Panel(ScreenArt.Whole, new Rgba(96, 12, 26, 70)));
            }

            PaintTitle(ui);
            ui.Add(TextFit.Line(new RectF(140f, 108f, 1000f, 30f), _line, HudStyle.NormalFont + 3f, HudStyle.Amber, UiAlign.Center));
            NeonFrame.Box(ui, Services.Icons, _box, _ending != null ? HudStyle.Amber : HudStyle.Danger);
            for (int i = 0; i < _statistics.Count; i++)
            {
                float top = _box.Y + 14f + i * RowHeight;
                Row row = _statistics[i];
                if (i > 0)
                {
                    ui.Add(UiItem.Panel(new RectF(_box.X + 20f, top, _box.Width - 40f, 1f), HudStyle.Dim.Faded(0.18f)));
                }

                ui.Add(UiItem.Text(new RectF(_box.X + 24f, top, 220f, RowHeight), row.Name, HudStyle.NormalFont + 1f, HudStyle.Dim));
                ui.Add(TextFit.Line(new RectF(_box.X + 244f, top, 232f, RowHeight), row.Value, HudStyle.NormalFont + 2f,
                    row.IsRecord ? HudStyle.Amber : HudStyle.Text, UiAlign.Right, isBold: true));
                if (row.IsRecord)
                {
                    var tag = new RectF(_box.Right + 10f, top + 4f, 170f, RowHeight - 8f);
                    ui.Add(UiItem.Panel(tag, new Rgba(40, 26, 6, 225)));
                    NeonFrame.Border(ui, tag, HudStyle.Amber);
                    ui.Add(UiItem.Sprite(new RectF(tag.X + 8f, tag.Y + 4f, 20f, 20f), Services.Icons.StarOn, Rgba.White));
                    ui.Add(TextFit.Line(new RectF(tag.X + 34f, tag.Y, tag.Width - 40f, tag.Height), _record, HudStyle.NormalFont,
                        HudStyle.Amber, isBold: true));
                }
            }

            ScreenArt.Footer(ui, _profileLine, HudStyle.Dim);
            NeonFrame.Box(ui, Services.Icons, _list.Area.Inflate(12f), HudStyle.Amber);
            _list.Paint(ui, Services.Seconds);
        }

        // Neben der Statistik: welches Ende es war, wie viele sie kennen und was der Sieg freischaltet.
        private void PaintEnding(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            float left = EndingBox.X + 20f;
            float width = EndingBox.Width - 40f;
            NeonFrame.Box(ui, Services.Icons, EndingBox, _color);
            ui.Add(UiItem.Text(new RectF(left, EndingBox.Y + 12f, width, 24f), texts.Get(_isNewEnding ? "endings.new" : "endings.title"),
                HudStyle.NormalFont, _isNewEnding ? HudStyle.Amber : HudStyle.Dim));
            ui.Add(TextFit.Line(new RectF(left, EndingBox.Y + 36f, width, 32f), texts.Get("endings." + _ending.Id + "_name"),
                HudStyle.BigFont, _color, isBold: true));
            ui.Add(TextFit.Line(new RectF(left, EndingBox.Y + 70f, width, 26f), _seenLine, HudStyle.NormalFont, HudStyle.Text));
            _unlockBlock.Paint(ui, _unlockLine, new RectF(left, EndingBox.Y + 104f, width, 80f), HudStyle.NormalFont, HudStyle.Amber);
        }

        // Beim Verlieren steht ein kalter Schatten neben der roten Schrift, wie eine defekte Leuchtreklame.
        private void PaintTitle(List<UiItem> ui)
        {
            const float size = 62f;
            var place = new RectF(60f, 30f, 1160f, 74f);
            if (_ending == null)
            {
                var shadow = new RectF(place.X + 3f, place.Y + 2f, place.Width, place.Height);
                ui.Add(TextFit.Line(shadow, _title, size, new Rgba(60, 200, 255, 110), UiAlign.Center, isBold: true));
            }

            ui.Add(TextFit.Line(place, _title, size, _color, UiAlign.Center, isBold: true));
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (_outro != null && !_outro.IsDone)
            {
                _outro.Update(input.Shared, input.DeltaSeconds);
                return FlowStep.None;
            }

            MenuEvent result = _list.Update(input.Shared);
            if (result.Kind != MenuEventKind.Back)
            {
                Services.Play(result.Kind);
            }

            return result.Kind != MenuEventKind.Activated ? FlowStep.None
                : result.Entry.Id == AgainId ? FlowStep.PlayAgain
                : result.Entry.Id == HeroesId ? FlowStep.NewRun : FlowStep.ToMenu;
        }

        // Nennt, was dieser Sieg freischaltet; danach steht es in den Einstellungen.
        private string UnlockLine(PlayerProfile profile)
        {
            return profile.Wins < 1 || profile.Wins > Services.Content.Tuning.Run.HolidayMax ? ""
                : Services.Texts.Fill(profile.Wins == 1 ? "menu.unlock_first" : "menu.unlock_next", profile.Wins);
        }

        private static string LineOf(UiTexts texts, PlayerProfile profile)
        {
            string line = texts.Fill("menu.profile_line", profile.Wins,
                System.Math.Max(profile.RunsStarted, profile.Wins + profile.Losses));
            return profile.Wins == 0 ? line : line + ", " + texts.Get("menu.profile_best_time") + " "
                + UiNumbers.Time(texts, profile.BestWinSeconds);
        }

        private void CollectStatistics(RunState run, RunRecords records)
        {
            UiTexts texts = Services.Texts;
            RunStatistics statistics = run.Statistics;
            Add("menu.stat_floor", texts.Fill("menu.stat_of", run.Floor, Services.Content.Tuning.Run.FloorCount),
                (records & RunRecords.Floor) != 0);
            Add("menu.stat_time", UiNumbers.Time(texts, statistics.PlaySeconds), (records & RunRecords.Time) != 0);
            Add("menu.stat_objectives", texts.Number(statistics.ObjectivesDone));
            Add("menu.stat_kills", texts.Number(statistics.Kills), (records & RunRecords.Kills) != 0);
            Add("menu.stat_downs", texts.Number(statistics.Downs), (records & RunRecords.Downs) != 0);
            Add("menu.stat_revives", texts.Number(statistics.Revives));
            Add("menu.stat_credits", texts.Number(statistics.EarnedCredits), (records & RunRecords.Credits) != 0);
            var kills = new List<KeyValuePair<string, int>>();
            foreach (StatisticCount count in statistics.WeaponKills)
            {
                kills.Add(new KeyValuePair<string, int>(count.Key, count.Count));
            }

            string weapon = FavouriteWeapon.Of(Services, kills);
            if (weapon != null)
            {
                Add("menu.stat_weapon", weapon);
            }
        }

        private void Add(string key, string value, bool isRecord = false)
        {
            _statistics.Add(new Row(Services.Texts.Get(key), value, isRecord));
        }

        /// <summary>Hält eine Zeile der Auswertung.</summary>
        private readonly struct Row
        {
            public readonly string Name;
            public readonly string Value;
            public readonly bool IsRecord;

            public Row(string name, string value, bool isRecord)
            {
                Name = name;
                Value = value;
                IsRecord = isRecord;
            }
        }
    }
}
