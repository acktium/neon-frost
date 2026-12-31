using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Zeigt das Profil über alle Läufe in zwei Tafeln: links die Läufe, rechts der Kampf.</summary>
    public sealed class StatisticsScreen : Screen
    {
        private const float PxPerKilometer = Sim.TilePx * 1000f;
        private const float LeftColumn = 60f;
        private const float Width = 570f;
        private const float Top = 100f;
        private const float RowHeight = 34f;

        private readonly PlayerProfile _profile;
        private readonly string _back;
        private readonly TextBlock _classBlock = new TextBlock();
        private readonly string _endingNames;
        private string _classWins;
        private readonly List<KeyValuePair<string, string>> _runs = new List<KeyValuePair<string, string>>();
        private readonly List<KeyValuePair<string, string>> _fight = new List<KeyValuePair<string, string>>();

        public StatisticsScreen(ScreenServices services, PlayerProfile profile) : base(services)
        {
            _profile = profile;
            _back = ScreenArt.BackHint(services);
            CollectRuns();
            CollectFight();
            _endingNames = SeenEndings.Names(services, profile);
        }

        public override void Paint(List<UiItem> ui)
        {
            UiTexts texts = Services.Texts;
            ScreenArt.Backdrop(ui, Services, 160);
            ScreenArt.Title(ui, texts.Get("menu.profile_title"));
            PaintColumn(ui, LeftColumn, texts.Get("menu.profile_runs"), _runs, HudStyle.Cyan);
            if (_classWins != null)
            {
                // Bis zu acht Klassen passen nicht in eine Zeile; sie stehen darunter.
                var place = new RectF(LeftColumn, Top + 64f + _runs.Count * RowHeight, Width, 88f);
                NeonFrame.Box(ui, Services.Icons, place, HudStyle.Cyan);
                _classBlock.Paint(ui, _classWins, new RectF(place.X + 24f, place.Y + 8f, Width - 48f, place.Height), HudStyle.NormalFont,
                    HudStyle.Text);
            }

            if (_endingNames != null)
            {
                var place = new RectF(LeftColumn, Top + 64f + _runs.Count * RowHeight + (_classWins == null ? 0f : 94f), Width, 34f);
                NeonFrame.Box(ui, Services.Icons, place, HudStyle.Cyan);
                ui.Add(TextFit.Line(new RectF(place.X + 24f, place.Y, Width - 48f, place.Height), _endingNames, HudStyle.NormalFont,
                    HudStyle.Text));
            }

            PaintColumn(ui, 650f, texts.Get("menu.profile_fight"), _fight, HudStyle.OfBrother(1));
            ScreenArt.Footer(ui, _back, HudStyle.Dim);
        }

        protected override FlowStep Step(in ScreenInput input)
        {
            if (!input.Shared.Has(MenuButtons.Back) && !input.Shared.Has(MenuButtons.Confirm))
            {
                return FlowStep.None;
            }

            Services.Play(MenuEventKind.Back);
            return FlowStep.Close;
        }

        private void PaintColumn(List<UiItem> ui, float left, string title, List<KeyValuePair<string, string>> rows, Rgba color)
        {
            NeonFrame.Box(ui, Services.Icons, new RectF(left, Top, Width, 58f + rows.Count * RowHeight), color);
            ui.Add(UiItem.Text(new RectF(left, Top + 10f, Width, 32f), title, HudStyle.BigFont, color, UiAlign.Center,
                isBold: true));
            for (int i = 0; i < rows.Count; i++)
            {
                float top = Top + 50f + i * RowHeight;
                ui.Add(UiItem.Text(new RectF(left + 24f, top, 230f, 30f), rows[i].Key, HudStyle.NormalFont, HudStyle.Dim));
                ui.Add(TextFit.Line(new RectF(left + 260f, top, Width - 284f, 30f), rows[i].Value, HudStyle.NormalFont + 1f, HudStyle.Text,
                    UiAlign.Right));
            }
        }

        private void CollectRuns()
        {
            UiTexts texts = Services.Texts;
            string none = texts.Get("menu.profile_none");

            // Ein Lauf aus der Zeit vor dem Profil kann enden, ohne dass sein Beginn gezählt wurde.
            Add(_runs, "menu.profile_started", texts.Number(System.Math.Max(_profile.RunsStarted, _profile.Wins + _profile.Losses)));
            Add(_runs, "menu.profile_won", texts.Number(_profile.Wins));
            Add(_runs, "menu.profile_lost", texts.Number(_profile.Losses));
            Add(_runs, "menu.profile_best_time", _profile.Wins > 0 ? UiNumbers.Time(texts, _profile.BestWinSeconds) : none);
            Add(_runs, "menu.profile_deepest", _profile.DeepestFloor > 0 ? texts.Number(_profile.DeepestFloor) : none);
            Add(_runs, "menu.stat_time", UiNumbers.Time(texts, _profile.Total(StatisticKind.PlaySeconds)));
            Add(_runs, "menu.stat_floors", StatisticKind.Floors);
            Add(_runs, "menu.stat_objectives", StatisticKind.Objectives);
            Add(_runs, "menu.profile_pair", BestPair() ?? none);
            Add(_runs, "endings.title", SeenEndings.Count(Services, _profile));
            _classWins = ClassWins();
            Add(_runs, "menu.profile_classes", _classWins == null ? none : "");
        }

        private void CollectFight()
        {
            UiTexts texts = Services.Texts;
            int bosses = 0;
            foreach (int count in _profile.BossKills.Values)
            {
                bosses += count;
            }

            Add(_fight, "menu.stat_kills", StatisticKind.Kills);
            Add(_fight, "menu.profile_bosses", texts.Number(bosses));
            Add(_fight, "menu.profile_psychos", StatisticKind.Psychos);
            Add(_fight, "menu.stat_downs", StatisticKind.Downs);
            Add(_fight, "menu.stat_revives", StatisticKind.Revives);
            Add(_fight, "menu.profile_chips", StatisticKind.ChipsUsed);
            Add(_fight, "menu.stat_credits", StatisticKind.EarnedCredits);
            Add(_fight, "menu.profile_spent", StatisticKind.SpentCredits);
            Add(_fight, "menu.stat_weapon", FavouriteWeapon.Of(Services, _profile.WeaponKills) ?? texts.Get("menu.profile_none"));
            Add(_fight, "menu.profile_implants", StatisticKind.Implants);
            Add(_fight, "menu.profile_distance", texts.Fill("menu.profile_kilometers", "n",
                UiNumbers.Short((float)(_profile.Total(StatisticKind.Distance) / PxPerKilometer))));
            Add(_fight, "menu.profile_secrets", StatisticKind.SecretRooms);
            Add(_fight, "menu.profile_dealt", StatisticKind.DamageDealt);
            Add(_fight, "menu.profile_taken", StatisticKind.DamageTaken);
        }

        private string ClassWins()
        {
            var parts = new List<string>();
            foreach (KeyValuePair<string, int> wins in _profile.WinsByClass)
            {
                if (Services.Content.Classes.Contains(wins.Key))
                {
                    parts.Add(Services.Texts.Fill("menu.stat_times", "name", Services.Content.Classes[wins.Key].Name, "n",
                        Services.Texts.Number(wins.Value)));
                }
            }

            return parts.Count > 0 ? string.Join(", ", parts) : null;
        }

        private string BestPair()
        {
            string pair = PlayerProfile.Highest(_profile.WinsByPair);
            if (pair == null)
            {
                return null;
            }

            var names = new List<string>();
            foreach (string id in pair.Split('+'))
            {
                names.Add(Services.Content.Classes.Contains(id) ? Services.Content.Classes[id].Name : id);
            }

            return string.Join(" + ", names);
        }

        private void Add(List<KeyValuePair<string, string>> rows, string key, StatisticKind kind)
        {
            Add(rows, key, _profile.Total(kind).ToString("0", System.Globalization.CultureInfo.InvariantCulture));
        }

        private void Add(List<KeyValuePair<string, string>> rows, string key, string value)
        {
            rows.Add(new KeyValuePair<string, string>(Services.Texts.Get(key), value));
        }
    }

    /// <summary>Nennt die Waffe mit den meisten Ausgeschalteten.</summary>
    internal static class FavouriteWeapon
    {
        /// <summary>"Neon-Katana (12)"; null, wenn noch niemand mit einer Waffe fiel.</summary>
        public static string Of(ScreenServices services, IEnumerable<KeyValuePair<string, int>> kills)
        {
            string best = null;
            int most = 0;
            foreach (KeyValuePair<string, int> kill in kills)
            {
                if (kill.Value > most && services.Content.Weapons.Contains(kill.Key))
                {
                    best = kill.Key;
                    most = kill.Value;
                }
            }

            return best == null ? null
                : services.Texts.Fill("menu.stat_times", "name", services.Content.Weapons[best].Name, "n", services.Texts.Number(most));
        }
    }
}
