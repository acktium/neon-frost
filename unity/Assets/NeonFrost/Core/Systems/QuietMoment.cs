using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Stiller Moment: Bleiben alle Brüder eine Weile zusammen an einem Feuerfass, tut ihnen die Wärme gut. Jedes Fass wirkt
    /// einmal, nie im Kampf, und nur, wenn jemand etwas davon hat.
    /// </summary>
    internal static class QuietMoment
    {
        public static void Step(FloorContext c)
        {
            CityQuiet tuning = c.Tuning.City.Quiet;
            CityState city = c.Floor.City;
            Prop place = city.QuietSeconds > 0f && StationHobo.IsAnyHurt(c) ? FindPlace(c.Floor, tuning) : null;
            int id = place == null ? 0 : place.Id;
            city.WarmSeconds = id != 0 && id == city.WarmPropId ? city.WarmSeconds + c.Dt : 0f;
            city.WarmPropId = id;
            if (id == 0 || city.WarmSeconds < tuning.Seconds)
            {
                return;
            }

            city.WarmedList.Add(id);
            city.WarmSeconds = 0f;
            foreach (Player player in c.Floor.PlayerList)
            {
                HealService.Heal(c, player, player.MaxHealth * tuning.HealthFraction);
            }

            c.Notice("run.quiet_moment");
        }

        private static Prop FindPlace(FloorState floor, CityQuiet tuning)
        {
            foreach (Prop prop in floor.PropList)
            {
                if (prop.Def.Id == tuning.Prop && !prop.IsDestroyed && !floor.City.WarmedList.Contains(prop.Id)
                    && IsEveryoneNear(floor, prop.Pos, tuning.RangePx))
                {
                    return prop;
                }
            }

            return null;
        }

        private static bool IsEveryoneNear(FloorState floor, Vec2 pos, float rangePx)
        {
            foreach (Player player in floor.PlayerList)
            {
                if (!player.IsStanding || Vec2.Distance(player.Pos, pos) > rangePx)
                {
                    return false;
                }
            }

            return floor.PlayerList.Count > 0;
        }
    }
}
