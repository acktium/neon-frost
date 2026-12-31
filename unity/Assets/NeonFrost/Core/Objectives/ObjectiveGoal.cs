using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Objectives
{
    /// <summary>
    /// Basis aller Auftragsarten. Sie liest den Zustand der Ziele und setzt nur Progress und Status in Objective.State;
    /// Belohnung, Meldung und Aufzug macht ObjectiveSystem. Unveränderlich.
    /// </summary>
    internal abstract class ObjectiveGoal
    {
        /// <summary>Einmal, wenn alle Ziele stehen: Total und Texte setzen, Ziele vorbereiten.</summary>
        public virtual void Prepare(FloorContext c, Objective objective)
        {
            ObjectiveTexts.Fill(c, objective);
            objective.State.Total = objective.Targets.Count > 0 ? objective.Targets.Count : 1;
        }

        /// <summary>Wie viele Ziele der Auftrag hier und jetzt hätte, bevor ihn jemand annimmt; 0 heißt: keine Angabe.</summary>
        public virtual int CountOn(FloorContext c)
        {
            return 0;
        }

        /// <summary>Sollen die Brüder diese Figur ausschalten, auch wenn sie ihnen nichts tut? Reine Lesefunktion.</summary>
        public virtual bool IsPrey(Objective objective, Npc npc)
        {
            return false;
        }

        /// <summary>In jedem Schritt, solange der Auftrag offen ist.</summary>
        public abstract void Step(FloorContext c, Objective objective);

        /// <summary>Wohin der Wegweiser zeigt; falsch, wenn es gerade kein Ziel gibt. Reine Lesefunktion.</summary>
        public abstract bool TryFindGoal(FloorState floor, Objective objective, out Vec2 pos);
    }
}
