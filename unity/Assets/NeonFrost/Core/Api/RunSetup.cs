using System;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Api
{
    /// <summary>Beschreibt, womit ein neuer Lauf beginnt.</summary>
    public sealed class RunSetup
    {
        /// <param name="seed">Startzahl; dieselbe Zahl mit denselben Eingaben ergibt denselben Lauf.</param>
        /// <param name="bigClass">Klasse von Kai (Kennung aus classes); leer, wenn er nicht mitspielt.</param>
        /// <param name="smallClass">Klasse von Milo; leer, wenn er nicht mitspielt.</param>
        /// <param name="options">Wahl der Brüder; null heißt: Vorgaben.</param>
        /// <param name="startFloor">Erste Ebene ab 1.</param>
        /// <param name="level">Feste Karte für die erste Ebene (Kennung aus levels); leer heißt: auslosen.</param>
        /// <param name="holidayLevel">Stufe des Heiligabend-Modus; 0 ist das gewöhnliche Spiel.</param>
        /// <param name="startStage">Erste Etage ab 1; 0 heißt: die der festen Karte, sonst die unterste.</param>
        /// <param name="isAlwaysWinter">Winter auf jeder Ebene statt der Reise durchs Jahr.</param>
        public RunSetup(ulong seed, string bigClass, string smallClass, RunOptions options = null, int startFloor = 1,
            string level = "", int holidayLevel = 0, int startStage = 0, bool isAlwaysWinter = false)
        {
            if (string.IsNullOrEmpty(bigClass) && string.IsNullOrEmpty(smallClass))
            {
                throw new ArgumentException("Mindestens ein Bruder muss mitspielen.");
            }

            Seed = seed;
            BigClass = bigClass ?? "";
            SmallClass = smallClass ?? "";
            Options = options ?? new RunOptions();
            StartFloor = startFloor;
            Level = level ?? "";
            StartStage = startStage;
            HolidayLevel = holidayLevel;
            IsAlwaysWinter = isAlwaysWinter;
        }

        public ulong Seed { get; }
        public string BigClass { get; }
        public string SmallClass { get; }
        public RunOptions Options { get; }
        public int StartFloor { get; }
        public string Level { get; }
        public int StartStage { get; }
        public int HolidayLevel { get; }
        public bool IsAlwaysWinter { get; }

        public string ClassOf(BrotherId brother)
        {
            return brother == BrotherId.Big ? BigClass : SmallClass;
        }
    }
}
