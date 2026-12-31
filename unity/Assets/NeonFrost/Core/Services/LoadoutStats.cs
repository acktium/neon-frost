using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Rechnet Dauerwerte eines Bruders zwischen den Ebenen, wenn es keinen Player gibt: aus Klasse, Implantaten und auf
    /// Wunsch einem, das er noch nicht hat. Ein Test hält das Ergebnis gleich mit dem Aufbau zu Beginn der Ebene.
    /// </summary>
    internal static class LoadoutStats
    {
        private const string StatFactorBlock = "stat_factor";
        private const string MaxHealthBlock = "max_health";
        private const string ShieldBlock = "shield_emitter";

        /// <param name="extraMod">Implantat, das dazukäme; leer ohne.</param>
        public static float MaxHealthOf(ContentDb content, BrotherLoadout loadout, string extraMod = "")
        {
            float health = content.Classes[loadout.Class].Health;
            foreach (BlockSpec spec in PassivesOf(content, loadout, extraMod))
            {
                health += spec.TypeName == MaxHealthBlock ? spec.Number("amount") : 0f;
            }

            return health;
        }

        public static float MaxShieldOf(ContentDb content, BrotherLoadout loadout, string extraMod = "")
        {
            float shield = 0f;
            foreach (BlockSpec spec in PassivesOf(content, loadout, extraMod))
            {
                shield = spec.TypeName == ShieldBlock ? System.MathF.Max(shield, spec.Number("shield")) : shield;
            }

            return shield;
        }

        /// <summary>Leben, mit dem der Bruder die nächste Ebene beginnt; dieselbe Rechnung wie LoadoutService.Restore.</summary>
        public static float StartHealthOf(ContentDb content, BrotherLoadout loadout)
        {
            float highest = MaxHealthOf(content, loadout);
            return System.MathF.Min(highest,
                System.MathF.Max(loadout.Health, highest * content.Tuning.Player.FloorStartHealthFraction));
        }

        /// <summary>Wert mit allen Faktoren aus Klasse und Implantaten, ohne Mittel, Wetter und Waffe.</summary>
        public static float Of(ContentDb content, BrotherLoadout loadout, StatKind stat, float baseValue, string extraMod = "")
        {
            StatSheet sheet = new StatSheet().Start((Stat)stat, baseValue);
            foreach (BlockSpec spec in PassivesOf(content, loadout, extraMod))
            {
                if (spec.TypeName == StatFactorBlock && spec.OpenReader().Enum<StatKind>("stat", "veränderter Wert") == stat)
                {
                    sheet.Multiply(StatSourceKind.Permanent, spec.TypeName, spec.Number("factor"));
                }
            }

            return sheet.Value;
        }

        private static List<BlockSpec> PassivesOf(ContentDb content, BrotherLoadout loadout, string extraMod)
        {
            var specs = new List<BlockSpec>(content.Classes[loadout.Class].Passives);
            foreach (string mod in loadout.Mods)
            {
                specs.AddRange(content.Mods[mod].Passives);
            }

            if (extraMod.Length > 0 && !loadout.ModList.Contains(extraMod))
            {
                specs.AddRange(content.Mods[extraMod].Passives);
            }

            return specs;
        }
    }
}
