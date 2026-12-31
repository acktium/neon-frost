using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Assets
{
    /// <summary>Nennt, woher die Musik eines Spielzustands kommt.</summary>
    public enum MusicSource
    {
        /// <summary>Stück aus tracks.</summary>
        Track,

        /// <summary>Stück des Viertels, in dem gespielt wird.</summary>
        District,

        /// <summary>Schleife aus sounds.json.</summary>
        Sound
    }

    /// <summary>Beschreibt ein Musikstück.</summary>
    public sealed class MusicTrackDef : Def
    {
        internal MusicTrackDef(string id, FieldReader r, float baseVolume) : base(id)
        {
            File = r.Text("file", "Datei in music/");
            LengthSeconds = r.Float("lengthSeconds", 1f, 3600f, "Länge");
            Gain = r.Float("gain", 0f, 2f, "Ausgleich der Lautheit");
            Volume = baseVolume * Gain;
        }

        public string File { get; }
        public float LengthSeconds { get; }
        public float Gain { get; }

        /// <summary>Lautstärke im Spiel: Grundlautstärke mal Ausgleich.</summary>
        public float Volume { get; }
    }

    /// <summary>Beschreibt die Musik eines Spielzustands und wie sie ein- und ausblendet.</summary>
    public sealed class MusicStateDef : Def
    {
        internal MusicStateDef(string id, FieldReader r) : base(id)
        {
            Source = r.Enum<MusicSource>("source", "Herkunft der Musik");
            FadeOutSeconds = r.Float("fadeOutSeconds", 0f, 30f, "Ausblenden der alten Musik");
            FadeInSeconds = r.Float("fadeInSeconds", 0f, 30f, "Einblenden der neuen Musik");
            if (Source != MusicSource.District)
            {
                TargetId = r.Key("id", Source == MusicSource.Track ? ContentKinds.Music : ContentKinds.Sounds, "Stück oder Schleife");
            }
        }

        public MusicSource Source { get; }
        public float FadeOutSeconds { get; }
        public float FadeInSeconds { get; }

        /// <summary>null, wenn das Viertel entscheidet.</summary>
        public string TargetId { get; }
    }

    /// <summary>Hält, wie weit die Musik im Kampf zurücktritt.</summary>
    public sealed class MusicDuckDef
    {
        internal MusicDuckDef(FieldReader r)
        {
            Boss = r.Float("boss", 0f, 1f, "Lautstärkefaktor im Bosskampf");
            CombatBase = r.Float("combatBase", 0f, 1f, "Lautstärkefaktor im Kampf");
            CombatPerAttacker = r.Float("combatPerAttacker", 0f, 1f, "Abzug je Angreifer");
            MaxAttackers = r.Int("maxAttackers", 0, 50, "höchstens gezählte Angreifer");
            CombatPerWindup = r.Float("combatPerWindup", 0f, 1f, "Abzug je laufender Ansage");
            MaxWindups = r.Int("maxWindups", 0, 50, "höchstens gezählte Ansagen");
            CombatFloor = r.Float("combatFloor", 0f, 1f, "leiser wird die Musik im Kampf nie");
            AttackSeconds = r.Float("attackSeconds", 0f, 10f, "Zeitkonstante beim Zurücktreten: so lange für 63 % des Wegs");
            ReleaseSeconds = r.Float("releaseSeconds", 0f, 10f, "Zeitkonstante der Rückkehr: so lange für 63 % des Wegs");
        }

        public float Boss { get; }
        public float CombatBase { get; }
        public float CombatPerAttacker { get; }
        public int MaxAttackers { get; }
        public float CombatPerWindup { get; }
        public int MaxWindups { get; }
        public float CombatFloor { get; }
        public float AttackSeconds { get; }
        public float ReleaseSeconds { get; }
    }

    /// <summary>Hält alle Angaben aus music/music.json.</summary>
    public sealed class MusicDef
    {
        internal MusicDef(FieldReader r)
        {
            BaseVolume = r.Float("baseVolume", 0f, 1f, "Grundlautstärke der Musik");
            MaxVolume = r.Float("maxVolume", 0f, 1f, "höchste Lautstärke der Musik");
            CancelFadeSeconds = r.Float("cancelFadeSeconds", 0f, 10f, "Blende, wenn ein Stück zurückkehrt, das noch ausklingt");
            ResumesPosition = r.Bool("resumePosition", "ein Stück geht dort weiter, wo es unterbrochen wurde");
            TreeRadiusPx = r.Float("treeRadiusPx", 0f, 2000f, "so nah am Weihnachtsbaum beginnt seine Musik");
            TreeReleasePx = r.Float("treeReleasePx", 0f, 2000f, "so fern vom Weihnachtsbaum endet sie");
            Duck = new MusicDuckDef(r.Object("duck", "Zurücktreten im Kampf"));
            var tracks = new List<MusicTrackDef>();
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("tracks", 1, 100, "Musikstücke"))
            {
                tracks.Add(new MusicTrackDef(entry.Key, entry.Value, BaseVolume));
            }

            var states = new List<MusicStateDef>();
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("states", 1, 50, "Musik je Spielzustand"))
            {
                states.Add(new MusicStateDef(entry.Key, entry.Value));
            }

            var moments = new Dictionary<string, string>(System.StringComparer.Ordinal);
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("moments", 0, 50,
                "besondere Augenblicke; steht unter demselben Namen ein Stück in tracks, spielt es, sonst die Musik von state"))
            {
                moments[entry.Key] = entry.Value.Text("state", "Zustand aus states: seine Blenden und, ohne eigenes Stück, seine Musik");
                if (!states.Exists(state => state.Id == moments[entry.Key]))
                {
                    entry.Value.ReportRule("state", "Der Zustand fehlt", moments[entry.Key], "ein Name aus states",
                        "Der Augenblick hätte keine Musik.", "Nimm zum Beispiel explore.");
                }
            }

            var byFloor = new Dictionary<int, string>();
            foreach (FieldReader entry in r.ObjectList("districts", 1, 50, "Musik je Viertel"))
            {
                string track = entry.Key("track", ContentKinds.Music, "Stück");
                foreach (int floor in entry.IntList("floors", 1, 99, 1, 20, "Ebenen des Viertels"))
                {
                    byFloor[floor] = track;
                }
            }

            Tracks = new DefTable<MusicTrackDef>(ContentKinds.Music, tracks);
            States = new DefTable<MusicStateDef>("music.states", states);
            StateByMoment = moments;
            TrackByFloor = byFloor;
        }

        public float BaseVolume { get; }
        public float MaxVolume { get; }
        public float CancelFadeSeconds { get; }
        public bool ResumesPosition { get; }
        public float TreeRadiusPx { get; }
        public float TreeReleasePx { get; }
        public MusicDuckDef Duck { get; }
        public DefTable<MusicTrackDef> Tracks { get; }
        public DefTable<MusicStateDef> States { get; }

        /// <summary>Zustand je besonderem Augenblick, zum Beispiel ending_rescued; Stücke dafür dürfen noch fehlen.</summary>
        public IReadOnlyDictionary<string, string> StateByMoment { get; }
        public IReadOnlyDictionary<int, string> TrackByFloor { get; }
    }
}
