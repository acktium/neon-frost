using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>Trägt, was der AudioDirector je Bild wissen muss.</summary>
    public struct AudioInput
    {
        /// <summary>Ereignisse der Kernschritte dieses Bildes.</summary>
        public IReadOnlyList<SimEvent> Events;

        /// <summary>Laufende Ebene; null in den Menüs.</summary>
        public FloorState Floor;

        public AudioScene Scene;

        /// <summary>Kennung des Endes; leer oder null, solange der Lauf nicht gewonnen ist.</summary>
        public string Ending;

        /// <summary>Klänge der Menüs, Kennungen aus sounds.json.</summary>
        public IReadOnlyList<string> UiSounds;

        /// <summary>Echte Zeit; läuft auch in der Pause.</summary>
        public float DeltaSeconds;

        public bool IsPaused;
    }
}
