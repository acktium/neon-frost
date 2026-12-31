using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Api
{
    /// <summary>Nennt die Werte, zu denen eine Implantatkarte Vorher und Nachher zeigen kann.</summary>
    public enum ModEffectKind
    {
        /// <summary>Höchstes Leben.</summary>
        MaxHealth,

        /// <summary>Höchster eigener Schild.</summary>
        MaxShield,

        /// <summary>Lauftempo in Pixeln je Sekunde.</summary>
        Speed,

        /// <summary>Wartezeit der Fähigkeit in Sekunden.</summary>
        AbilityCooldown,

        /// <summary>Wartezeit der Ausweichrolle in Sekunden.</summary>
        RollCooldown,

        /// <summary>Anteil des Schadens, der ankommt, 0 bis 1.</summary>
        DamageTaken,

        /// <summary>Leben nach der Rettung vor dem Niedergang; Vorher ist 0.</summary>
        SecondLife,

        /// <summary>Unter so viel Leben beginnt die Raserei; Vorher ist 0.</summary>
        RageBelow
    }

    /// <summary>Hält einen Wert eines Bruders ohne und mit einem Implantat.</summary>
    public readonly struct ModEffect
    {
        public readonly ModEffectKind Kind;
        public readonly float Before;
        public readonly float After;

        internal ModEffect(ModEffectKind kind, float before, float after)
        {
            Kind = kind;
            Before = before;
            After = after;
        }
    }

    /// <summary>Beantwortet für das Lagerfeuer, was ein angebotenes Implantat bei genau diesem Bruder verändert.</summary>
    public static class ModEffects
    {
        /// <summary>Alle Werte, die sich ändern, in der Reihenfolge von ModEffectKind; leer, wenn nur die Beschreibung hilft.</summary>
        public static IReadOnlyList<ModEffect> Of(GameSession session, BrotherId brother, string mod)
        {
            ContentDb content = session.Content;
            BrotherLoadout loadout = session.Run.LoadoutOf(brother);
            ClassDef playable = content.Classes[loadout.Class];
            var effects = new List<ModEffect>();
            float highest = LoadoutStats.MaxHealthOf(content, loadout, mod);
            Add(effects, ModEffectKind.MaxHealth, LoadoutStats.MaxHealthOf(content, loadout), highest);
            Add(effects, ModEffectKind.MaxShield, LoadoutStats.MaxShieldOf(content, loadout),
                LoadoutStats.MaxShieldOf(content, loadout, mod));
            AddStat(effects, ModEffectKind.Speed, StatKind.MoveSpeed, playable.SpeedPxPerSecond, content, loadout, mod);
            AddStat(effects, ModEffectKind.AbilityCooldown, StatKind.AbilityCooldown, playable.AbilityCooldownSeconds,
                content, loadout, mod);
            AddStat(effects, ModEffectKind.RollCooldown, StatKind.RollCooldown, content.Tuning.Player.RollCooldownSeconds,
                content, loadout, mod);

            // Der Deckel für alle Panzerungen gilt auch hier, sonst verspräche die Karte zu viel.
            float least = 1f - content.Tuning.Combat.MaxDamageReduction;
            Add(effects, ModEffectKind.DamageTaken,
                System.MathF.Max(least, LoadoutStats.Of(content, loadout, StatKind.DamageTaken, 1f)),
                System.MathF.Max(least, LoadoutStats.Of(content, loadout, StatKind.DamageTaken, 1f, mod)));
            foreach (BlockSpec spec in content.Mods[mod].Passives)
            {
                if (spec.TypeName == "second_life")
                {
                    Add(effects, ModEffectKind.SecondLife, 0f, highest * spec.Number("healthFraction"));
                }
                else if (spec.TypeName == "low_health_rage")
                {
                    Add(effects, ModEffectKind.RageBelow, 0f, highest * spec.Number("belowHealthFraction"));
                }
            }

            return effects;
        }

        private static void AddStat(List<ModEffect> effects, ModEffectKind kind, StatKind stat, float baseValue, ContentDb content,
            BrotherLoadout loadout, string mod)
        {
            Add(effects, kind, LoadoutStats.Of(content, loadout, stat, baseValue),
                LoadoutStats.Of(content, loadout, stat, baseValue, mod));
        }

        private static void Add(List<ModEffect> effects, ModEffectKind kind, float before, float after)
        {
            if (before != after)
            {
                effects.Add(new ModEffect(kind, before, after));
            }
        }
    }
}
