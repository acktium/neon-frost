using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Zeichnet den Kasten eines stehenden Bruders: Leben, Schild, Waffe, Magazin, Item, Fähigkeit und Zustände.</summary>
    public sealed class BrotherPanel
    {
        private const float Padding = 10f;
        private const float StripWidth = 4f;
        private const float IconSize = 28f;
        private const float SmallIconSize = 18f;
        private const float FaceSize = 40f;
        private const float NameWidth = 46f;
        private const int HealthTicks = 8;

        // Neben dem Waffenbild steht der Name, darunter klein die übrigen Waffen; rechts davon Magazin und Vorrat.
        private const float TextLeft = 34f;
        private const float GunNameWidth = 92f;
        private const float AmmoLeft = 126f;
        private const float GoodHealth = 0.5f;
        private const float LowHealth = 0.3f;

        private readonly ContentDb _content;
        private readonly UiTexts _texts;
        private readonly KeyNames _keys;
        private readonly HudIcons _icons;
        private readonly StatusLine _status;
        private readonly HackTexts _hacks;

        public BrotherPanel(ContentDb content, UiTexts texts, KeyNames keys, HudIcons icons)
        {
            _content = content;
            _texts = texts;
            _keys = keys;
            _icons = icons;
            _status = new StatusLine(texts);
            _hacks = new HackTexts(texts);
        }

        /// <param name="time">Laufende Zeit für das Pulsieren bei wenig Leben.</param>
        public void Paint(List<UiItem> ui, RectF area, Player player, in HudInput input, float time)
        {
            int brother = (int)player.Brother;
            PaintFrame(ui, area, brother);
            ui.Add(UiItem.Sprite(new RectF(area.X + 8f, area.Y + 6f, FaceSize, FaceSize), _icons.Face(brother, player.Class.Id),
                Rgba.White));
            float left = area.X + Padding + StripWidth;
            float right = area.X + FaceSize + 16f;
            float head = area.Right - Padding - right;
            float width = area.Width - Padding * 2f - StripWidth;
            ui.Add(UiItem.Text(new RectF(right, area.Y + 5f, NameWidth, 18f), _texts.Get(HudStyle.NameKey(brother)),
                HudStyle.SmallFont + 2f, HudStyle.OfBrother(brother), isBold: true));
            _status.Paint(ui, new RectF(right + NameWidth, area.Y + 5f, head - NameWidth, 18f), player);
            PaintHealth(ui, new RectF(right, area.Y + 25f, head, 16f), player, time);
            PaintGun(ui, left, area.Y + 52f, player, input.Session);
            PaintItem(ui, area.Right - Padding, area.Y + 52f, player);
            PaintAbility(ui, new RectF(left, area.Y + 90f, width, 16f), player, input.KindOf(brother));
        }

        /// <summary>Hintergrund, Rahmen und Streifen in Bruderfarbe; auch der Kasten eines Liegenden hat ihn.</summary>
        internal static void PaintFrame(List<UiItem> ui, RectF area, int brother)
        {
            NeonFrame.Plate(ui, area, HudStyle.OfBrother(brother));
            ui.Add(UiItem.Panel(new RectF(area.X, area.Y, StripWidth, area.Height), HudStyle.OfBrother(brother)));
        }

        /// <summary>Lebensfarbe; unter der letzten Schwelle pulsiert sie ruhig.</summary>
        private Rgba HealthColor(float fraction, float time)
        {
            if (fraction > GoodHealth)
            {
                return HudStyle.Good;
            }

            if (fraction > LowHealth)
            {
                return HudStyle.Warn;
            }

            float pulse = 0.5f + 0.5f * MathF.Sin(time * MathUtil.TwoPi / _content.Tuning.Hud.LowHealthPulseSeconds);
            return Rgba.Lerp(HudStyle.Danger, new Rgba(170, 40, 50), pulse);
        }

        private void PaintHealth(List<UiItem> ui, RectF bar, Player player, float time)
        {
            ui.Add(UiItem.Bar(bar, player.HealthFraction, HealthColor(player.HealthFraction, time), HudStyle.BarBack));

            // Feine Teilstriche: So ist ein Achtel Leben abzulesen, ohne zu rechnen.
            for (int i = 1; i < HealthTicks; i++)
            {
                ui.Add(UiItem.Panel(new RectF(bar.X + bar.Width * i / HealthTicks, bar.Y, 1f, bar.Height), new Rgba(8, 12, 24, 110)));
            }

            ui.Add(UiItem.Text(bar, _texts.Fill("hud.health", (int)MathF.Ceiling(player.Health), (int)MathF.Ceiling(player.MaxHealth)),
                HudStyle.SmallFont, Rgba.White, UiAlign.Center, isBold: true));
            if (player.MaxShield > 0f && player.Shield > 0f)
            {
                ui.Add(UiItem.Text(new RectF(bar.X, bar.Y, bar.Width - 6f, bar.Height),
                    _texts.Fill("hud.shield", (int)MathF.Ceiling(player.Shield)), HudStyle.SmallFont, new Rgba(190, 215, 255),
                    UiAlign.Right));
                ui.Add(UiItem.Bar(new RectF(bar.X, bar.Bottom + 2f, bar.Width, 5f), player.Shield / player.MaxShield, HudStyle.Shield,
                    HudStyle.BarBack));
            }
        }

        private void PaintGun(List<UiItem> ui, float left, float top, Player player, GameSession session)
        {
            WeaponSlot gun = player.Weapons.Active;
            if (gun != null)
            {
                Rgba number = gun.Magazine > 0 ? HudStyle.Text : HudStyle.Danger;
                ui.Add(UiItem.Sprite(new RectF(left, top, IconSize, IconSize), _icons.Of(gun.Def.Id), Rgba.White));
                ui.Add(TextFit.Line(new RectF(left + TextLeft, top - 3f, GunNameWidth, 17f), gun.Def.Name, HudStyle.SmallFont,
                    HudStyle.Text));
                ui.Add(UiItem.Text(new RectF(left + AmmoLeft, top - 2f, 40f, 30f), _texts.Number(gun.Magazine), 24f, number,
                    UiAlign.Right, isBold: true));
                string reserve = gun.Def.HasEndlessAmmo ? "" : _texts.Fill("hud.reserve", gun.Reserve);
                ui.Add(TextFit.Line(new RectF(left + AmmoLeft + 43f, top + 3f, 38f, 24f), reserve, HudStyle.SmallFont + 1f,
                    gun.HasReserve ? HudStyle.Dim : HudStyle.Danger));
                PaintGunLine(ui, new RectF(left + AmmoLeft, top + 28f, 78f, 5f), player, gun, session);
            }

            float x = left + TextLeft;
            for (int i = 0; i < player.Weapons.Guns.Count; i++)
            {
                if (i != player.Weapons.ActiveGun)
                {
                    PaintSmallIcon(ui, x, top + 14f, player.Weapons.Guns[i].Def);
                    x += SmallIconSize + 4f;
                }
            }

            if (player.Weapons.Melee != null)
            {
                PaintSmallIcon(ui, x, top + 14f, player.Weapons.Melee);
            }
        }

        // Unter dem Magazin steht nur, was gerade zählt: Nachladen, Sperre, Aufladung oder Hitze.
        private void PaintGunLine(List<UiItem> ui, RectF bar, Player player, WeaponSlot gun, GameSession session)
        {
            if (gun.IsReloading)
            {
                ui.Add(UiItem.Bar(bar, Preview.ReloadFraction(player), HudStyle.Amber, HudStyle.BarBack));
            }
            else if (BrotherGauges.TryFind(session, player, _content.Tuning.Hud.HeatGaugeFrom, out float fill, out Rgba color))
            {
                ui.Add(UiItem.Bar(bar, fill, color, HudStyle.BarBack));
            }
        }

        private void PaintSmallIcon(List<UiItem> ui, float left, float top, WeaponDef weapon)
        {
            SpriteRef icon = _icons.Of(weapon.Id);
            if (icon.Exists)
            {
                ui.Add(UiItem.Sprite(new RectF(left, top, SmallIconSize, SmallIconSize), icon, Rgba.White.Faded(0.75f)));
            }
        }

        private void PaintItem(List<UiItem> ui, float right, float top, Player player)
        {
            ItemStack stack = player.Inventory.Current;
            if (stack == null)
            {
                return;
            }

            ui.Add(UiItem.Sprite(new RectF(right - 34f - IconSize, top, IconSize, IconSize), _icons.Of(stack.Item), Rgba.White));
            ui.Add(UiItem.Text(new RectF(right - 32f, top + 2f, 32f, 24f), _texts.Fill("hud.stack", stack.Count), HudStyle.NormalFont,
                HudStyle.Text));
            if (player.Inventory.Items.Count > 1)
            {
                // Punkte zeigen, dass es noch andere Items zum Durchschalten gibt.
                for (int i = 0; i < player.Inventory.Items.Count; i++)
                {
                    var dot = new RectF(right - 62f + i * 8f, top + 30f, 5f, 3f);
                    ui.Add(UiItem.Panel(dot, i == player.Inventory.Selected ? HudStyle.Cyan : HudStyle.BarBack));
                }
            }
        }

        private void PaintAbility(List<UiItem> ui, RectF bar, Player player, DeviceKind device)
        {
            float fraction = Preview.AbilityFraction(player);
            bool isActive = player.Ability.IsCloaked || player.Ability.ActiveLeft > 0f;
            bool isReady = fraction >= 1f && player.Ability.JamLeft <= 0f;
            Rgba color = isReady || isActive ? new Rgba(24, 120, 150) : new Rgba(70, 80, 112);
            ui.Add(UiItem.Bar(bar, fraction, color, HudStyle.BarBack));
            bool isHacker = player.Ability.MemoryMax > 0f;
            string name = isHacker ? _hacks.NameOf(player.Ability.HackProgram) : player.Class.AbilityName;
            string text = isActive ? _texts.Fill("hud.ability_active", "name", name)
                : isReady ? _texts.Fill("hud.ability_ready", "name", name, "key", _keys.Of(device, GameAction.Ability))
                : _texts.Fill("hud.ability_wait", "name", name, "n",
                    _texts.Number((int)MathF.Ceiling(MathF.Max(player.Ability.CooldownLeft, player.Ability.JamLeft))));
            ui.Add(TextFit.Line(new RectF(bar.X + 6f, bar.Y, bar.Width - 12f, bar.Height), text, HudStyle.SmallFont,
                isReady || isActive ? Rgba.White : HudStyle.Dim, UiAlign.Center));
            if (isHacker)
            {
                PaintHackDots(ui, bar, player.Ability.HackProgram);
                var memory = new RectF(bar.X, bar.Bottom - 3f, bar.Width, 3f);
                ui.Add(UiItem.Bar(memory, player.Ability.Memory / player.Ability.MemoryMax, HudStyle.Good, HudStyle.BarBack));
            }
        }

        /// <summary>Vier Punkte über dem Balken: welcher Hack gewählt ist und dass es noch andere gibt.</summary>
        private static void PaintHackDots(List<UiItem> ui, RectF bar, HackProgram program)
        {
            for (int i = 0; i < HackTexts.ProgramCount; i++)
            {
                var dot = new RectF(bar.X + i * 8f, bar.Y - 5f, 5f, 3f);
                ui.Add(UiItem.Panel(dot, i == (int)program ? HudStyle.Cyan : HudStyle.BarBack));
            }
        }
    }
}
