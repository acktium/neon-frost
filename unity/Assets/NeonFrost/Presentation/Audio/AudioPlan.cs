using System.Collections.Generic;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>Beschreibt einen Klang, der in diesem Bild einmal beginnt.</summary>
    public struct SoundPlay
    {
        /// <summary>Kennung aus sounds/sounds.json; die Datei (Variante) steht in File.</summary>
        public string Sound;

        /// <summary>Nummer der Datei in SoundDef.Files; der Host würfelt nicht selbst.</summary>
        public int File;

        /// <summary>Fertiger Pegel 0 bis 1: Lautstärke, Entfernung, Wände und Optionen sind eingerechnet.</summary>
        public float Gain;

        /// <summary>-1 links, 0 Mitte, 1 rechts.</summary>
        public float Pan;

        /// <summary>Abspieltempo und Tonhöhe; 1 ist normal.</summary>
        public float Pitch;

        /// <summary>Dämpfung hinter Wänden: 0 klar, 1 ganz dumpf. Der Host übersetzt das in einen Tiefpass.</summary>
        public float Muffle;
    }

    /// <summary>
    /// Beschreibt, wie laut eine Schleife jetzt sein soll. Der Host gleitet dorthin (SoundDef.GlidePerSecond) und blendet
    /// jede Schleife aus, die im Plan fehlt.
    /// </summary>
    public struct LoopTarget
    {
        public string Sound;
        public float Gain;
        public float Pan;
        public float Muffle;
    }

    /// <summary>
    /// Beschreibt, welche Musik jetzt laufen soll. Ändert sich Track, blendet der Host in FadeOutSeconds aus und das neue
    /// Stück in FadeInSeconds ein; Gain darf sich jedes Bild ändern (leiser im Kampf).
    /// </summary>
    public struct MusicWish
    {
        /// <summary>Kennung aus music/music.json; leer: Stille.</summary>
        public string Track;

        /// <summary>Fertiger Pegel 0 bis 1, Optionen eingerechnet.</summary>
        public float Gain;

        public float FadeOutSeconds;
        public float FadeInSeconds;
    }

    /// <summary>Trägt alles, was in einem Bild zu hören ist; wird je Bild geleert und neu gefüllt.</summary>
    public sealed class AudioPlan
    {
        public List<SoundPlay> Sounds { get; } = new List<SoundPlay>(32);
        public List<LoopTarget> Loops { get; } = new List<LoopTarget>(16);
        public MusicWish Music { get; set; }

        public void Clear()
        {
            Sounds.Clear();
            Loops.Clear();
            Music = default;
        }
    }
}
