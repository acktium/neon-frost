using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Host;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Audio
{
    /// <summary>
    /// Prüft jede Klangdatei aus Content/sounds: nicht still, nicht übersteuert, kein Knacken am Rand, Schleifen ohne hörbare Naht,
    /// Länge wie eingetragen. Ersetzt kein Ohr: Ob ein Klang gut ist, hört nur ein Mensch.
    /// </summary>
    internal static class SoundCheck
    {
        public const string FindingId = "KLANG";
        public const string Folder = "Content/sounds/";

        private const float MinPeak = 0.1f;
        private const float MinRms = 0.005f;
        private const float MaxPeak = 0.93f;
        private const float MaxLoudShare = 0.001f;
        private const int MaxFlatTop = 8;
        private const float MaxEdge = 0.02f;
        private const float UsualFactor = 1.5f;
        private const float AlwaysFine = 0.01f;
        private const float MinPartShare = 0.25f;
        private const float MinShotSeconds = 0.015f;
        private const float MaxShotSeconds = 9f;
        private const float MinLoopSeconds = 9.9f;
        private const float MaxLoopSeconds = 60f;
        private const float LengthTolerance = 0.02f;
        private const string MusicGroup = "music";

        /// <summary>Prüft alle Klänge und gibt die Funde zurück; count sagt, wie viele Dateien gelesen wurden.</summary>
        public static List<Finding> Run(ContentDb content, string contentFolder, out int count)
        {
            count = content.Sounds.All.Sum(sound => sound.Files.Count);
            return content.Sounds.All.AsParallel().AsOrdered().SelectMany(sound => RunOne(sound, contentFolder)).ToList();
        }

        private static List<Finding> RunOne(SoundDef sound, string contentFolder)
        {
            var findings = new List<Finding>();
            float longest = 0f;
            foreach (string file in sound.Files)
            {
                string path = Path.Combine(contentFolder, "sounds", file);
                if (!File.Exists(path))
                {
                    findings.Add(Problem(file, "Die Datei fehlt.", "Datei nach Content/sounds legen oder den Eintrag \"" + sound.Id
                        + "\" in sounds.json ändern."));
                    continue;
                }

                WavFile wave = WavFile.Parse(File.ReadAllBytes(path), file);
                var measure = new WaveMeasure(wave.Samples, wave.Channels, wave.SampleRate);
                longest = MathF.Max(longest, measure.Seconds);
                Judge(file, measure, sound.IsLoop, sound.Group == MusicGroup, findings);
            }

            if (longest > 0f && MathF.Abs(longest - sound.LengthSeconds) > LengthTolerance)
            {
                findings.Add(Problem("sounds.json", "\"" + sound.Id + "\": lengthSeconds " + Text(sound.LengthSeconds) + ", die Datei ist "
                    + Text(longest) + " s lang.", "In sounds.json \"lengthSeconds\": " + Text(longest) + " eintragen."));
            }

            return findings;
        }

        /// <summary>Die Meldung einer unlesbaren Klangdatei, auch aus parallelem Lesen; null bei jeder anderen Ausnahme.</summary>
        public static string BrokenFile(Exception error)
        {
            Exception first = error is AggregateException many && many.InnerExceptions.Count > 0 ? many.InnerExceptions[0] : error;
            return first is InvalidDataException ? first.Message : null;
        }

        /// <summary>Fund für eine Datei, die sich gar nicht lesen lässt; message nennt Datei und Grund.</summary>
        public static Finding Unreadable(string message)
        {
            return new Finding(FindingId, "Klangdatei lässt sich nicht lesen", Folder, 0, message,
                "Die Datei als wav mit 16 Bit (PCM), mono oder stereo, neu speichern und noch einmal prüfen.");
        }

        /// <summary>Beurteilt eine einzelne Welle und hängt höchstens je Mangel einen Fund an.</summary>
        public static void Judge(string file, WaveMeasure wave, bool isLoop, bool isMusic, List<Finding> findings)
        {
            float min = isLoop ? MinLoopSeconds : MinShotSeconds;
            float max = isLoop ? MaxLoopSeconds : MaxShotSeconds;
            if (wave.Seconds < min || wave.Seconds > max)
            {
                findings.Add(Problem(file, "Länge " + Text(wave.Seconds) + " s; üblich sind " + Text(min) + " bis " + Text(max) + " s.",
                    "Datei kürzen oder verlängern; kurze Schleifen fallen als Wiederholung auf."));
                return;
            }

            if (wave.Peak < MinPeak || wave.Rms < MinRms)
            {
                findings.Add(Problem(file, "Fast still: Spitze " + Text(wave.Peak) + ", Effektivwert " + Text(wave.Rms) + ".",
                    "Lauter machen: Spitze zwischen 0,1 und 0,93. Die Lautstärke im Spiel regelt \"volume\" in sounds.json."));
                return;
            }

            int flatTop = wave.LongestFlatTop();
            if (wave.Peak > MaxPeak || wave.LoudShare > MaxLoudShare || flatTop > MaxFlatTop)
            {
                findings.Add(Problem(file, "Übersteuert: Spitze " + Text(wave.Peak) + ", " + flatTop + " gleich hohe Werte hintereinander.",
                    "Leiser machen, bis die Spitze höchstens 0,93 beträgt; eine abgeschnittene Welle aus dem Original neu speichern."));
            }

            if (isLoop)
            {
                JudgeLoop(file, wave, isMusic, findings);
            }
            else if (wave.Edge() > MaxEdge)
            {
                findings.Add(Problem(file, "Randklick: Die Welle beginnt oder endet bei " + Text(wave.Edge()) + " statt bei 0.",
                    "An Anfang und Ende einige Millisekunden ein- und ausblenden."));
            }
        }

        private static void JudgeLoop(string file, WaveMeasure wave, bool isMusic, List<Finding> findings)
        {
            (float seam, float usualSeam) = wave.Seam();
            (float bend, float usualBend) = wave.Bend();
            if (seam > MathF.Max(UsualFactor * usualSeam, AlwaysFine) || bend > MathF.Max(UsualFactor * usualBend, AlwaysFine))
            {
                findings.Add(Problem(file, "Naht hörbar: Sprung " + Text(seam) + " (üblich " + Text(usualSeam) + "), Knick " + Text(bend)
                    + " (üblich " + Text(usualBend) + ").", "Das Ende in den Anfang überblenden, damit die Schleife ohne Knacken läuft."));
            }

            if (!isMusic && wave.QuietestPart() < MinPartShare * wave.Rms)
            {
                findings.Add(Problem(file, "Loch in der Schleife: Ein Achtel ist viel leiser als der Rest.",
                    "Die leise Stelle füllen oder herausschneiden."));
            }
        }

        private static Finding Problem(string file, string actual, string remedy)
        {
            return new Finding(FindingId, "Klangdatei ist nicht in Ordnung", Folder + file, 0, actual, remedy);
        }

        private static string Text(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
