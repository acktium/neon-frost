using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Interactions
{
    /// <summary>Beschreibt, was die Aktionstaste jetzt tun würde.</summary>
    internal readonly struct InteractionTarget
    {
        public readonly Interaction Interaction;

        /// <summary>Kennung von Figur, Fund, Prop oder Tür.</summary>
        public readonly int Id;

        public readonly Vec2 Pos;

        /// <summary>Haltezeit in Sekunden; 0 heißt: ein Druck genügt.</summary>
        public readonly float Seconds;

        /// <summary>Preis in Credits; 0 heißt frei.</summary>
        public readonly int PriceCredits;

        /// <summary>Textschlüssel der Beschriftung ("Aufhelfen"); leer, solange es den Text noch nicht gibt.</summary>
        public readonly string TextKey;

        /// <summary>Textschlüssel des Grundes, warum es gerade nicht geht; leer, wenn es geht.</summary>
        public readonly string Refusal;

        /// <summary>Zahlen für die Erklärzeile, siehe ServiceOffer.</summary>
        public readonly int Count;

        public readonly int Reward;

        public InteractionTarget(Interaction interaction, int id, Vec2 pos, float seconds, int priceCredits = 0, string textKey = "",
            string refusal = "", int count = 0, int reward = 0)
        {
            Interaction = interaction;
            Id = id;
            Pos = pos;
            Seconds = seconds;
            PriceCredits = priceCredits;
            TextKey = textKey;
            Refusal = refusal;
            Count = count;
            Reward = reward;
        }
    }

    /// <summary>
    /// Basis aller Handlungen der Aktionstaste. TryFind ist eine reine Lesefunktion; Ausführung und Anzeige benutzen beide sie.
    /// </summary>
    internal abstract class Interaction
    {
        /// <summary>Sucht das nächste passende Ziel in Reichweite dieses Bruders.</summary>
        public abstract bool TryFind(FloorContext c, Player player, out InteractionTarget target);

        /// <summary>In jedem Schritt des Haltens: Lärm, Klicken, Verdacht.</summary>
        public virtual void Hold(FloorContext c, Player player, in InteractionTarget target)
        {
        }

        /// <summary>Druck oder volle Haltezeit. Bei target.Refusal nur Refused melden und nichts verbrauchen.</summary>
        public abstract void Complete(FloorContext c, Player player, in InteractionTarget target);
    }
}
