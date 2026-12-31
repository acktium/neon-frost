using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Zeichnet das Fadenkreuz in Bruderfarbe: an der Maus, beim Gamepad als Zielmarke vor der Figur.</summary>
    public sealed class CrosshairPainter
    {
        private const string Option = "crosshair";
        private const string BigChoice = "big";
        private const float Size = 39f;
        private const float BigSize = 53f;
        private const float PadDistancePx = 110f;

        private readonly HudIcons _icons;
        private readonly AppSettings _settings;

        public CrosshairPainter(HudIcons icons, AppSettings settings)
        {
            _icons = icons;
            _settings = settings;
        }

        public void Paint(List<UiItem> ui, Player player, in HudInput input)
        {
            int brother = (int)player.Brother;
            SeatDevice device = input.Seats.Device(brother);
            if (player.IsDowned || player.IsHidden || device == SeatDevice.None
                || (device == SeatDevice.KeyboardMouse && !input.HasPointer))
            {
                return;
            }

            ViewPlan view = input.Plan.ViewOf(brother);
            bool isPad = device == SeatDevice.Gamepad;
            Vec2 at = isPad ? view.WorldToLogical(player.Pos + player.Facing * PadDistancePx) : input.Pointer;
            if (isPad && !view.LogicalRect.Contains(at))
            {
                return;
            }

            bool isBig = _settings.Choice(Option) == BigChoice;
            float size = isBig ? BigSize : Size;
            ui.Add(UiItem.Sprite(RectF.FromCenter(at, size, size), _icons.Crosshair(brother, isPad, isBig), Rgba.White));
        }
    }
}
