using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Der einzige Weg, Alarm auszulösen: Gegner, Kameras, Aufträge und Tresore rufen Raise.</summary>
    internal static class AlarmService
    {
        /// <summary>Löst Alarm aus oder verlängert ihn auf den vollen Wert. Wer dadurch wachsam wird, entscheidet AlarmSystem.</summary>
        /// <param name="reason">Anlass aus AlarmReasons; die Anzeige nennt ihn.</param>
        public static void Raise(FloorContext c, Vec2 pos, int sourceId, string reason)
        {
            AlarmState alarm = c.Floor.Alarm;
            if (!alarm.IsActive)
            {
                alarm.Count++;
                c.Emit(new SimEvent(SimEventKind.AlarmChanged, sourceId, pos: pos, amount: c.Tuning.Alarm.AlarmSeconds,
                    key: reason));
            }

            alarm.Left = c.Tuning.Alarm.AlarmSeconds;
            alarm.Pos = pos;
        }
    }

    /// <summary>
    /// Der einzige Weg, ein Verbrechen zu melden. Treffer und Tote meldet BrainReactions selbst; Diebstahl meldet, wer ihn
    /// feststellt. Die Bewertung steht in AlarmCrimes.
    /// </summary>
    internal static class WantedService
    {
        /// <param name="kind">hit, kill oder theft; so steht es auch im Ereignis Crime.</param>
        public static void ReportCrime(FloorContext c, string kind, int offenderId, int victimId, Vec2 pos)
        {
            // Die Datei steht nicht in der Besitzliste; der leere Rumpf ruft nur die eigene Datei auf.
            AlarmCrimes.Report(c, kind, offenderId, victimId, pos);
        }
    }
}
