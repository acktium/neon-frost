using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeigt das Ende eines Laufs: beim Sieg erst den Ausklang, dann die Statistik und wie es weitergeht.</summary>
    public sealed class EndScreen : Screen
    {
        private const float LockSeconds = 0.5f;

        private const string AgainId = "again";
        private const string HeroesId = "heroes";
        private const string MenuId = "menu";

        private readonly bool _isVictory;
        private readonly Dialogue _outro;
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
            _isVictory = session.Phase == SessionPhase.Victory;
            UiTexts texts = services.Texts;
            _outro = _isVictory ? new Dialogue(texts.All("dialogs.outro"), services.Content.Tuning.Menu) : null;
            _line = _isVictory ? UnlockLine(profile) : texts.Get("menu.over_text", session.Run.Floor);
            var entries = new[]
            {
                MenuEntry.Action(AgainId, texts.Get("menu.again")), MenuEntry.Action(HeroesId, texts.Get("menu.new_heroes")),
                MenuEntry.Action(MenuId, texts.Get("menu.to_menu"))
            };
            _list = new MenuList(entries, new RectF(440f, 520f, 400f, 132f), new MenuModelStyle());
            CollectStatistics(session.Run, records);
        }

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            if (_isVictory)
            {
                CityDawn.Paint(ui, Services, Age, (byte)(_outro.IsDone ? 150 : 90));
            }
            else
            {
                ScreenArt.Veil(ui);
            }

            if (_isVictory && !_outro.IsDone)
            {
                _outro.Paint(ui, new RectF(140f, 200f, 1000f, 300f));
                return;
            }

            var title = new RectF(60f, 60f, 1160f, 60f);
            ui.Add(UiItem.Text(title, texts.Get(_isVictory ? "menu.victory_title" : "menu.over_title"), 40f,
                _isVictory ? HudStyle.Amber : HudStyle.Danger, UiAlign.Center));
            ui.Add(TextFit.Line(new RectF(140f, 124f, 1000f, 30f), _line, HudStyle.NormalFont + 2f, HudStyle.Text, UiAlign.Center));
            for (int i = 0; i < _statistics.Count; i++)
            {
                float top = 172f + i * 38f;
                Row row = _statistics[i];
                ui.Add(UiItem.Panel(new RectF(400f, top, 480f, 34f), HudStyle.Panel));
                ui.Add(UiItem.Text(new RectF(420f, top, 220f, 34f), row.Name, HudStyle.NormalFont + 1f, HudStyle.Dim));
                ui.Add(TextFit.Line(new RectF(640f, top, 220f, 34f), row.Value, HudStyle.NormalFont + 1f,
                    row.IsRecord ? HudStyle.Amber : HudStyle.Text, UiAlign.Right));
                if (row.IsRecord)
                {
                    ui.Add(UiItem.Sprite(new RectF(890f, top + 7f, 20f, 20f), Services.Icons.StarOn, Rgba.White));
                    ui.Add(UiItem.Text(new RectF(916f, top, 200f, 34f), _record, HudStyle.NormalFont, HudStyle.Amber));
                }
            }

            ScreenArt.Footer(ui, _profileLine, HudStyle.Dim);
            _list.Paint(ui);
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
