using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Assets;
using NeonFrost.Tools.Audio;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Misst Länge und Lautheit aller Musikstücke und druckt, was in Content/music/music.json stehen sollte. Es ändert nichts.
    /// </summary>
    internal sealed class MusicCommand : ICommand
    {
        private const float GainTolerance = 0.02f;
        private const float LengthTolerance = 0.5f;

        public string Name => "music";
        public string Summary => "misst Länge und Lautheit der Musik und druckt die Werte für music.json (Zusatz: Ordner)";

        public int Run(string[] args, ToolContext context)
        {
            ContentDb content = ToolContent.Load(context);
            if (content == null)
            {
                return 1;
            }

            string folder = args.Length > 0 ? args[0] : Path.Combine(context.UnityRoot, "..", "music");
            if (!Directory.Exists(folder))
            {
                context.Out.WriteLine("Der Musikordner fehlt. Er liegt neben dem Ordner unity und heißt music; sonst den Ordner angeben.");
                return 2;
            }

            bool isComplete = true;
            var tracks = new List<MusicLevels>();
            foreach (string path in Directory.GetFiles(folder).Where(MusicLevels.CanRead).OrderBy(path => path, StringComparer.Ordinal))
            {
                MusicLevels track = MusicLevels.Measure(path, out string problem);
                if (track == null)
                {
                    context.Out.WriteLine(problem);
                    isComplete = false;
                    continue;
                }

                tracks.Add(track);
            }

            float quietest = MusicLevels.Quietest(tracks);
            foreach (MusicLevels track in tracks)
            {
                context.Out.WriteLine(Describe(content.Music, track, MusicLevels.GainOf(track.Rms, quietest)));
            }

            context.Out.WriteLine(tracks.Count + " Stücke gemessen. Ein neues, leiseres Stück senkt den Ausgleich aller anderen.");
            return isComplete ? 0 : 1;
        }

        /// <summary>Eine Zeile je Stück: Messwerte, der passende JSON-Teil und ob er schon so eingetragen ist.</summary>
        public static string Describe(MusicDef music, MusicLevels track, float gain)
        {
            MusicTrackDef entry = MusicLevels.FindTrack(music, track.File);
            string state = "in music.json noch nicht eingetragen";
            if (entry != null)
            {
                bool isSame = MathF.Abs(entry.Gain - gain) <= GainTolerance
                    && MathF.Abs(entry.LengthSeconds - track.Seconds) <= LengthTolerance;
                state = isSame ? "stimmt mit music.json überein" : "WEICHT von music.json AB (dort gain " + Text(entry.Gain)
                    + ", lengthSeconds " + Text(entry.LengthSeconds) + ")";
            }

            return track.File + ": Effektivwert " + Text(track.Rms) + ", Spitze " + Text(track.Peak) + "   " + state + "\n   \"file\": \""
                + track.File + "\", \"lengthSeconds\": " + Text(track.Seconds) + ", \"gain\": " + Text(gain) + ", \"volume\": "
                + Text(music.BaseVolume * gain);
        }

        private static string Text(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
