using System;

namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Liest einen Speichertext, der auch stimmen muss. Stimmt er nicht, legt der Speicher ihn beiseite, und die Sicherung
    /// davor kommt an die Reihe: Ein kaputter Stand kostet höchstens den letzten Schritt und wird nie still überschrieben.
    /// </summary>
    internal static class SaveReader
    {
        /// <param name="isValid">Prüft den Inhalt; falsch heißt beschädigt oder unpassend.</param>
        /// <param name="wasDamaged">Wahr, wenn mindestens ein Stand beiseite gelegt wurde.</param>
        public static bool TryRead(ISaveStore store, string name, Func<string, bool> isValid, out string text, out bool wasDamaged)
        {
            wasDamaged = false;
            bool isThere = store.TryLoad(name, out text);
            while (isThere && !isValid(text))
            {
                wasDamaged = true;
                isThere = store.TryRecover(name, out text);
            }

            return isThere;
        }
    }
}
