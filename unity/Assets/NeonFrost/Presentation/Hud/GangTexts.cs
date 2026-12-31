using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Setzt in Meldungen über Gangs ein, worum es geht: {gang}, {rival}, {street}, {place} und {n}. Der Kern meldet nur die
    /// Nummer der Gang und eine Zahl.
    /// </summary>
    internal static class GangTexts
    {
        public static string Fill(string text, in SimEvent notice, FloorState floor, UiTexts texts)
        {
            GangCorner corner = floor.Gangs.Find(notice.TargetId);
            if (corner == null || text.IndexOf('{') < 0)
            {
                return text;
            }

            int number = (int)MathF.Round(notice.Amount2);
            return text.Replace("{gang}", corner.Name).Replace("{rival}", floor.Gangs.War.RivalName)
                .Replace("{street}", floor.Gangs.War.Street).Replace("{place}", texts.Get("names.directions", number))
                .Replace("{n}", texts.Number(number));
        }
    }
}
