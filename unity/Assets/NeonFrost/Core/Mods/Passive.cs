using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Basis aller Dauerwirkungen von Klassen, Implantaten und Elite-Affixen. PassiveService ruft diese Haken für jede
    /// Dauerwirkung einer Figur in fester Reihenfolge. Uhr und Zähler stehen im PassiveSlot. Unveränderlich.
    /// </summary>
    internal abstract class Passive
    {
        /// <summary>Einmal beim Anlegen, auch zu Beginn jeder Ebene. Nur bei isNew darf es einmalige Geschenke geben (Heilung).</summary>
        public virtual void Install(FloorContext c, Actor owner, PassiveSlot slot, bool isNew)
        {
        }

        /// <summary>
        /// Trägt zu einem Wert bei: sheet.Multiply oder sheet.Add, wenn sheet.Stat passt. Reine Lesefunktion, läuft oft.
        /// </summary>
        public virtual void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
        }

        /// <summary>In jedem Schritt.</summary>
        public virtual void Step(FloorContext c, Actor owner, PassiveSlot slot)
        {
        }

        /// <summary>Der Träger hat eine Figur getroffen und Schaden gemacht.</summary>
        public virtual void AfterHitDealt(FloorContext c, Actor owner, PassiveSlot slot, Actor target, in HitRequest request,
            in HitResult result)
        {
        }

        /// <summary>Der Träger wurde getroffen und hat Schaden genommen.</summary>
        public virtual void AfterHitTaken(FloorContext c, Actor owner, PassiveSlot slot, in HitRequest request, in HitResult result)
        {
        }

        /// <summary>Der Träger hat eine Figur getötet.</summary>
        public virtual void AfterKill(FloorContext c, Actor owner, PassiveSlot slot, Npc victim)
        {
        }

        /// <summary>
        /// Der Träger hat gerade kein Leben mehr. Wahr heißt: Die Wirkung hat ihn über HealService gerettet, er fällt nicht.
        /// </summary>
        public virtual bool TrySave(FloorContext c, Actor owner, PassiveSlot slot)
        {
            return false;
        }

        /// <summary>
        /// Wahr heißt: Dieser Treffer gilt dem Träger nicht. Nur für Brüder gefragt; reine Lesefunktion ohne Zufall.
        /// </summary>
        public virtual bool Blocks(Actor owner, PassiveSlot slot, in HitRequest request)
        {
            return false;
        }

        /// <summary>Der Träger ist tot (nur Figuren, die keine Brüder sind).</summary>
        public virtual void AfterDeath(FloorContext c, Npc owner, PassiveSlot slot)
        {
        }
    }
}
