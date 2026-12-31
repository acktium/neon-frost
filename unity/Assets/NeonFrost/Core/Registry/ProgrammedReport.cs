using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Registry
{
    /// <summary>Nennt für den Prüfbefehl, welche Bausteine noch nicht programmiert sind.</summary>
    public static class ProgrammedReport
    {
        /// <summary>Je Familie mit Lücken eine deutsche Zeile; leer, wenn alles programmiert ist.</summary>
        public static IReadOnlyList<string> Missing()
        {
            var blocks = new GameBlocks();
            var lines = new List<string>();
            foreach (BlockFamily family in (BlockFamily[])System.Enum.GetValues(typeof(BlockFamily)))
            {
                var missing = new List<string>();
                foreach (string name in blocks.TypeNames(family))
                {
                    if (!blocks.IsProgrammed(family, name))
                    {
                        missing.Add(name);
                    }
                }

                if (missing.Count > 0)
                {
                    lines.Add("Noch nicht programmiert, " + BlockFamilyNames.Of(family) + ": " + string.Join(", ", missing) + ".");
                }
            }

            return lines;
        }
    }
}
