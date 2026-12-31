using NeonFrost.Core.Defs.Assets;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>Beschreibt einen gewünschten Klang, bevor Entfernung, Wände und Stimmenzahl entscheiden.</summary>
    public struct SoundRequest
    {
        public SoundDef Sound;

        /// <summary>Pegel an der Quelle, 0 bis 1.</summary>
        public float Level;

        public Vec2 Pos;

        /// <summary>Falsch: überall gleich laut in der Mitte (Meldungen, Oberfläche, eigene Belohnung).</summary>
        public bool IsPlaced;

        /// <summary>Wahr: fällt nie weg und behält seinen Mindestpegel.</summary>
        public bool IsMandatory;

        /// <summary>Nur ohne Ort: festes Panorama, -1 links bis 1 rechts.</summary>
        public float Pan;

        /// <summary>Nur ohne Ort: feste Dumpfheit, 0 klar bis 1 ganz dumpf.</summary>
        public float Muffle;
    }
}
