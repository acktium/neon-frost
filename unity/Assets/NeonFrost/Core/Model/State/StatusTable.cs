using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>Beschreibt einen andauernden Zustand: wie er heißt, was seine Stärke in Ruhe ist und ob er festhält.</summary>
    public sealed class StatusEntry
    {
        internal StatusEntry(StatusKind kind, string key, float restStrength, PlayerMode? holdMode = null)
        {
            Kind = kind;
            Key = key;
            RestStrength = restStrength;
            HoldMode = holdMode;
        }

        public StatusKind Kind { get; }

        /// <summary>Englische Kennung für Ereignisse und Klänge; das Wort im HUD heißt in texts/hud.json hud.&lt;Kennung&gt;.</summary>
        public string Key { get; }

        /// <summary>Stärke ohne diesen Zustand; auf sie fällt er am Ende zurück. 1 heißt: ein Faktor ohne Wirkung.</summary>
        public float RestStrength { get; }

        /// <summary>Modus, in den ein Bruder dadurch gerät; ohne Wert hält der Zustand niemanden fest.</summary>
        public PlayerMode? HoldMode { get; }
    }

    /// <summary>
    /// Die eine Liste aller andauernden Zustände. Ein neuer Zustand ist ein Wert in StatusKind und eine Zeile hier; Dauer, Stärke,
    /// Ende und Meldung macht StatusService dann von selbst. Die Reihenfolge der Zeilen ist frei.
    /// </summary>
    public static class StatusTable
    {
        public static readonly IReadOnlyList<StatusEntry> All = new[]
        {
            new StatusEntry(StatusKind.Burning, "burning", 1f),
            new StatusEntry(StatusKind.Chilled, "chilled", 1f),
            new StatusEntry(StatusKind.Frozen, "frozen", 1f, PlayerMode.Frozen),
            new StatusEntry(StatusKind.Stunned, "stunned", 1f, PlayerMode.Stunned),
            new StatusEntry(StatusKind.Asleep, "asleep", 1f, PlayerMode.Asleep),
            new StatusEntry(StatusKind.Slowed, "slowed", 1f)
        };

        /// <summary>Zeile eines Zustands; fehlt sie, ist das ein Fehler im Programm.</summary>
        public static StatusEntry Of(StatusKind kind)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Kind == kind)
                {
                    return All[i];
                }
            }

            throw new InvalidOperationException("StatusKind." + kind + " fehlt in StatusTable.All.");
        }
    }
}
