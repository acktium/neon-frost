using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Assets
{
    /// <summary>Nennt die Klanggruppen; sie bestimmen, wem ein Klang bei Platzmangel weicht.</summary>
    public enum SoundCategory
    {
        Weapon,
        Hit,
        Ui,
        Voice,
        World,
        Loop
    }

    /// <summary>Beschreibt einen Klang aus sounds/sounds.json: Dateien, Lautstärke, Hörweite und Wiederholsperre.</summary>
    public sealed class SoundDef : Def
    {
        internal SoundDef(string id, FieldReader r) : base(id)
        {
            Category = r.Enum<SoundCategory>("category", "Klanggruppe");
            Files = r.TextList("files", 1, 20, "Dateien in sounds/, je Abspielen wird eine gewählt");
            IsLoop = r.Bool("loop", "läuft ohne Ende");
            Volume = r.Float("volume", 0f, 1f, "übliche Lautstärke");
            LengthSeconds = r.Float("lengthSeconds", 0.01f, 600f, "Länge der längsten Datei");
            if (IsLoop)
            {
                Group = r.Text("group", "Gruppe der Schleife (weather, bed, emitter, indoor, music)");
                District = r.IntOr("district", -1, 20, -1, "nur in diesem Viertel, gezählt ab 0; -1 heißt überall");
                PropKinds = r.Has("propKinds")
                    ? r.KeyList("propKinds", ContentKinds.Props, 1, 20, "Props, von denen die Schleife kommt")
                    : Array.Empty<string>();
                GlidePerSecond = r.FloatOr("glidePerSecond", 0f, 20f, 0f, "Lautstärkeänderung je Sekunde");
                RadiusPx = r.FloatOr("radiusPx", 0f, 5000f, 0f, "Hörweite; 0 heißt überall gleich laut");
                return;
            }

            VolumeMin = r.Float("volumeMin", 0f, 1f, "leiseste Lautstärke im Spiel");
            VolumeMax = r.Float("volumeMax", 0f, 1f, "lauteste Lautstärke im Spiel");
            PitchJitter = r.Float("pitchJitter", 0f, 1f, "zufällige Tonhöhe als Anteil");
            VariantRates = r.FloatList("variantRates", 0.1f, 4f, 0, 20, "Abspieltempo je Datei");
            MinGapSeconds = r.Float("minGapSeconds", 0f, 10f, "Wiederholsperre");
            IsGapEverywhere = r.BoolOr("gapEverywhere", false, "die Wiederholsperre gilt überall statt je Ort");
            Priority = r.Int("priority", 0, 100, "Vorrang bei Platzmangel; höher gewinnt");
            IsMandatory = r.Bool("mandatory", "darf nie wegfallen");
            RadiusPx = r.Float("radiusPx", 0f, 5000f, "Hörweite");
            WallKeep = r.Float("wallKeep", 0f, 1f, "Anteil der Lautstärke, der je Wand bleibt");
            MinGain = r.FloatOr("minGain", 0f, 1f, 0f, "leiser wird der Klang nie, egal wie fern");
        }

        public SoundCategory Category { get; }
        public IReadOnlyList<string> Files { get; }
        public bool IsLoop { get; }
        public float Volume { get; }
        public float LengthSeconds { get; }
        public string Group { get; } = "";
        public int District { get; } = -1;
        public IReadOnlyList<string> PropKinds { get; } = Array.Empty<string>();
        public float GlidePerSecond { get; }
        public float VolumeMin { get; }
        public float VolumeMax { get; }
        public float PitchJitter { get; }
        public IReadOnlyList<float> VariantRates { get; } = Array.Empty<float>();
        public float MinGapSeconds { get; }
        public bool IsGapEverywhere { get; }
        public int Priority { get; }
        public bool IsMandatory { get; }
        public float RadiusPx { get; }
        public float WallKeep { get; }
        public float MinGain { get; }
    }
}
