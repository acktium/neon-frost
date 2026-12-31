using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Basis aller Klassenfähigkeiten. AbilitySystem fragt Refusal, ruft Execute und startet erst danach die Abklingzeit aus
    /// der Klasse; eine wirkungslose Fähigkeit kostet also nichts. Laufender Zustand steht in Player.Ability. Unveränderlich.
    /// </summary>
    internal abstract class Ability
    {
        /// <summary>
        /// Textschlüssel des Grundes, warum sie jetzt nichts bewirken würde; null heißt: sie wirkt.
        /// Reine Lesefunktion: Preview ruft sie ebenso auf wie die Ausführung.
        /// </summary>
        public abstract string Refusal(FloorState floor, Player player);

        public abstract void Execute(FloorContext c, Player player);

        /// <summary>Läuft in jedem Schritt, auch ohne Einsatz: laufende Wirkung führen, Speicher nachladen.</summary>
        public virtual void Step(FloorContext c, Player player)
        {
        }
    }
}
