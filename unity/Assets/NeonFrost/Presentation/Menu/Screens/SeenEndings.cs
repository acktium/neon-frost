using System.Collections.Generic;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Presentation.App;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Nennt, welche Enden die Brüder schon gesehen haben; unbekannte Kennungen im Profil zählen nicht.</summary>
    internal static class SeenEndings
    {
        /// <summary>"2 von 6 gesehen".</summary>
        public static string Count(ScreenServices services, PlayerProfile profile)
        {
            int seen = 0;
            foreach (EndingDef ending in services.Content.Tuning.Endings.All)
            {
                seen += profile.Endings.ContainsKey(ending.Id) ? 1 : 0;
            }

            return services.Texts.Fill("endings.seen", seen, services.Content.Tuning.Endings.All.Count);
        }

        /// <summary>Namen der gesehenen Enden; null, solange es keines gibt.</summary>
        public static string Names(ScreenServices services, PlayerProfile profile)
        {
            var names = new List<string>();
            foreach (EndingDef ending in services.Content.Tuning.Endings.All)
            {
                if (profile.Endings.ContainsKey(ending.Id))
                {
                    names.Add(services.Texts.Get("endings." + ending.Id + "_name"));
                }
            }

            return names.Count > 0 ? string.Join(", ", names) : null;
        }
    }
}
