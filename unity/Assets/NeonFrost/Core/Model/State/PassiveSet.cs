using System.Collections.Generic;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält eine angelegte Dauerwirkung mit ihrem laufenden Zustand. Der Baustein selbst ist unveränderlich;
    /// was er sich merken muss, steht hier.
    /// </summary>
    public sealed class PassiveSlot
    {
        internal PassiveSlot(string source, Mods.Passive block)
        {
            Source = source;
            Block = block;
        }

        /// <summary>Kennung der Klasse, des Implantats oder des Affixes, von dem sie stammt.</summary>
        public string Source { get; }

        /// <summary>Anzeigename der Herkunft für StatSheet.Explain.</summary>
        public string SourceName { get; internal set; } = "";

        internal Mods.Passive Block { get; }

        /// <summary>Freie Uhr des Bausteins in Sekunden: Abklingzeit, Zeit bis zum nächsten Schuss der Drohne.</summary>
        public float Timer { get; internal set; }

        /// <summary>Freier Zähler des Bausteins: verbrauchtes zweites Leben, Stufe.</summary>
        public int Counter { get; internal set; }
    }

    /// <summary>Hält alle Dauerwirkungen einer Figur in der Reihenfolge, in der sie dazukamen.</summary>
    public sealed class PassiveSet
    {
        internal readonly List<PassiveSlot> SlotList = new List<PassiveSlot>();

        public IReadOnlyList<PassiveSlot> Slots => SlotList;

        /// <summary>Deckkraft im Bild 0 bis 1; unter 1 nur durch Tarnhaut.</summary>
        public float Opacity { get; internal set; } = 1f;

        /// <summary>Halbe Breite und Höhe des Rechtecks in Pixeln, in dem der Träger Gegner durch Wände sieht; 0 ohne.</summary>
        public Math.Vec2 SenseHalfSizePx { get; internal set; }
    }
}
