using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.App
{
    /// <summary>Füllt InputOptions aus der einen Quelle: Schwellen aus tuning/input.json, Totzone aus den Einstellungen.</summary>
    public static class SettingsInput
    {
        private const string DeadZoneOption = "dead_zone";

        /// <summary>Beim Start und nach jeder geänderten Einstellung aufrufen.</summary>
        public static void Apply(ContentDb content, AppSettings settings, InputOptions target)
        {
            InputTuning tuning = content.Tuning.Input;
            target.DeadZone = settings.Value(DeadZoneOption);
            target.OuterMargin = tuning.OuterMargin;
            target.AimExtra = tuning.AimExtra;
            target.TriggerThreshold = tuning.TriggerThreshold;
            target.MenuStick = tuning.MenuStick;
            target.SneakBelow = tuning.SneakBelow;
            target.SneakUntil = tuning.SneakUntil;
            target.RepeatDelay = tuning.RepeatDelaySeconds;
            target.RepeatInterval = tuning.RepeatIntervalSeconds;
        }
    }
}
