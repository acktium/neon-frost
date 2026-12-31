using System;

namespace NeonFrost.Core.Content.Rules
{
    /// <summary>Prüft überall dieselbe Regel: Steht neben einem Min-Feld das gleichnamige Max-Feld, ist Min nicht größer.</summary>
    internal static class MinMaxRule
    {
        public static void Check(JsonValue source, string path, RuleReport report)
        {
            if (source.Kind == JsonKind.List)
            {
                for (int i = 0; i < source.Items.Count; i++)
                {
                    Check(source.Items[i], path + "[" + i + "]", report);
                }
            }

            if (source.Kind != JsonKind.Object)
            {
                return;
            }

            string prefix = path.Length == 0 ? "" : path + ".";
            foreach (JsonMember member in source.Members)
            {
                Check(member.Value, prefix + member.Name, report);
                JsonMember max = member.Value.Kind == JsonKind.Number ? source.Find(PartnerOf(member.Name)) : null;
                if (max != null && max.Value.Kind == JsonKind.Number && member.Value.Number > max.Value.Number)
                {
                    report.Broken(prefix + member.Name, "Kleinstwert über dem Höchstwert", member.Value.Describe(),
                        "höchstens " + max.Value.Describe() + " (" + max.Name + ")", ProblemFactory.DefaultConsequence,
                        "Tausche oder berichtige die beiden Werte.");
                }
            }
        }

        private static string PartnerOf(string name)
        {
            if (name.StartsWith("min", StringComparison.Ordinal))
            {
                return "max" + name.Substring("min".Length);
            }

            int index = name.IndexOf("Min", StringComparison.Ordinal);
            return index < 0 ? "" : name.Substring(0, index) + "Max" + name.Substring(index + "Min".Length);
        }
    }
}
