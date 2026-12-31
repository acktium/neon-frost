using System.Collections.Generic;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält das Versteck eines Bruders: worin er steckt, wer davon weiß und wie weit man ihn schon herausholt.</summary>
    public sealed class HideoutState
    {
        internal readonly List<int> WitnessList = new List<int>();

        /// <summary>Kennung von Spind oder Müllcontainer; 0, solange er nicht drin ist.</summary>
        public int PropId { get; internal set; }

        /// <summary>Wo er beim Einsteigen stand; dorthin steigt er wieder aus.</summary>
        public Vec2 EntryPos { get; internal set; }

        /// <summary>Freier Platz vor dem Versteck; dorthin gehen die, die ihn suchen.</summary>
        public Vec2 AccessPos { get; internal set; }

        /// <summary>Kennungen der Figuren, die ihn einsteigen sahen oder gefunden haben.</summary>
        public IReadOnlyList<int> Witnesses => WitnessList;

        /// <summary>Kamera, Geschütz oder Zeuge hat das Versteck gemeldet: Jeder Gegner in der Nähe weiß davon.</summary>
        public bool IsReported { get; internal set; }

        /// <summary>Restliche Sekunden, in denen das Versteck bekannt ist; 0 heißt: Niemand weiß davon.</summary>
        public float KnownLeft { get; internal set; }

        /// <summary>Wie nah ein Suchender daran ist, ihn zu bemerken, 0 bis 1.</summary>
        public float Discovery { get; internal set; }

        /// <summary>Kennung dessen, der ihn herausholen will; 0 ohne.</summary>
        public int OpenerId { get; internal set; }

        /// <summary>So lange wird das Versteck schon aufgerissen; 0, solange niemand davorsteht.</summary>
        public float OpenSeconds { get; internal set; }

        internal void Clear()
        {
            PropId = 0;
            WitnessList.Clear();
            IsReported = false;
            KnownLeft = 0f;
            Discovery = 0f;
            OpenerId = 0;
            OpenSeconds = 0f;
        }
    }
}
