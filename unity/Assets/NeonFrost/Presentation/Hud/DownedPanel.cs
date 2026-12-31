using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Zeichnet den Kasten eines liegenden Bruders: Fortschritt des Aufhelfens und was als Nächstes geschieht.</summary>
    public sealed class DownedPanel
    {
        private const float Padding = 14f;

        private readonly UiTexts _texts;
        private readonly KeyNames _keys;

        public DownedPanel(UiTexts texts, KeyNames keys)
        {
            _texts = texts;
            _keys = keys;
        }

        public void Paint(List<UiItem> ui, RectF area, Player player, in HudInput input)
        {
            int brother = (int)player.Brother;
            BrotherPanel.PaintFrame(ui, area, brother);
            float width = area.Width - Padding * 2f;
            string name = _texts.Get(HudStyle.NameKey(brother));
            ui.Add(TextFit.Line(new RectF(area.X + Padding, area.Y + 10f, width, 26f), _texts.Fill("hud.down_title", "name", name),
                HudStyle.NormalFont + 1f, HudStyle.Danger));
            float progress = ProgressOf(input, player);
            ui.Add(UiItem.Bar(new RectF(area.X + Padding, area.Y + 44f, width, 14f), progress, HudStyle.Good, HudStyle.BarBack));
            ui.Add(TextFit.Line(new RectF(area.X + Padding, area.Y + 70f, width, 24f), Consequence(input, player, progress),
                HudStyle.NormalFont - 1f, HudStyle.Text));
        }

        private static Player OtherOf(in HudInput input, Player player)
        {
            return input.Floor.PlayerOf(player.Brother == BrotherId.Big ? BrotherId.Small : BrotherId.Big);
        }

        private static float ProgressOf(in HudInput input, Player player)
        {
            Player other = OtherOf(input, player);
            bool isHelping = other != null && !other.IsDowned && other.Interaction.TargetId == player.Id;
            return isHelping ? MathUtil.Clamp01(other.Interaction.Progress) : 0f;
        }

        private string Consequence(in HudInput input, Player player, float progress)
        {
            Player other = OtherOf(input, player);
            if (other != null && !other.IsDowned)
            {
                string name = _texts.Get(HudStyle.NameKey((int)other.Brother));
                return progress > 0f
                    ? _texts.Fill("hud.down_helped", "name", name)
                    : _texts.Fill("hud.down_wait", "name", name, "key",
                        _keys.HoldOf(input.KindOf((int)other.Brother), GameAction.Interact));
            }

            DefeatPreview next = HudPreview.Defeat(input.Session);
            int seconds = (int)MathF.Ceiling(next.SecondsLeft);
            switch (next.Outcome)
            {
                case DefeatOutcome.Chip:
                    return _texts.Fill("hud.down_chip", seconds, next.ChipsAfter);
                case DefeatOutcome.Setback:
                    return _texts.Fill(StageLabel.SetbackKeyFor(input.Floor, "hud.down_setback"), seconds, next.CreditsLost);
                default:
                    return _texts.Fill("hud.down_end", seconds);
            }
        }
    }
}
