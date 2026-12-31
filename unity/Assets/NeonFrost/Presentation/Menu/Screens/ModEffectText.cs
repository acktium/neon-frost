using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Schreibt, was ein Implantat bei diesem Bruder verändert: "Leben 175 statt 150".</summary>
    internal static class ModEffectText
    {
        private const float Percent = 100f;

        /// <summary>Leer, wenn das Implantat keinen Wert ändert, den man vergleichen kann.</summary>
        public static string Of(ScreenServices services, GameSession session, BrotherId brother, string mod)
        {
            var parts = new List<string>();
            foreach (ModEffect effect in ModEffects.Of(session, brother, mod))
            {
                parts.Add(services.Texts.Fill(KeyOf(effect.Kind), "n", Show(effect.Kind, effect.After), "m",
                    Show(effect.Kind, effect.Before)));
            }

            return string.Join(", ", parts);
        }

        private static string KeyOf(ModEffectKind kind)
        {
            switch (kind)
            {
                case ModEffectKind.MaxHealth: return "menu.effect_health";
                case ModEffectKind.MaxShield: return "menu.effect_shield";
                case ModEffectKind.Speed: return "menu.effect_speed";
                case ModEffectKind.AbilityCooldown: return "menu.effect_ability";
                case ModEffectKind.RollCooldown: return "menu.effect_roll";
                case ModEffectKind.DamageTaken: return "menu.effect_damage";
                case ModEffectKind.SecondLife: return "menu.effect_second";
                default: return "menu.effect_rage";
            }
        }

        private static string Show(ModEffectKind kind, float value)
        {
            if (kind == ModEffectKind.Speed)
            {
                return UiNumbers.Short(value / Sim.TilePx);
            }

            bool isWhole = kind == ModEffectKind.DamageTaken;
            float shown = kind == ModEffectKind.DamageTaken ? value * Percent : value;
            return UiNumbers.Short(isWhole ? System.MathF.Round(shown) : shown);
        }
    }
}
