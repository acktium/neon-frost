using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Basis aller Verhalten von Figuren, die kein Boss sind. BrainSystem ruft Think in jedem Schritt für wache, handlungsfähige
    /// Figuren in der Nähe der Brüder. Ein Brain bewegt nichts selbst: Es setzt Brain.WantedVelocity und Facing, bittet
    /// AttackDirector um Rechte und löst fällige Ansagen aus. Alles Gemerkte steht in NpcBrainState. Unveränderlich.
    /// </summary>
    internal abstract class Brain
    {
        /// <summary>Kämpft überhaupt. Falsch bei Passanten, Personal und Geiseln: Sie werden nie Ziel des Alarms.</summary>
        public virtual bool IsFighter => false;

        /// <summary>Greift nur an, wenn die Brüder etwas verbrochen oder zuerst angegriffen haben.</summary>
        public virtual bool OnlyWhenProvoked => false;

        /// <summary>Greift alle Lebenden an, nicht nur die Brüder.</summary>
        public virtual bool AttacksEveryone => false;

        /// <summary>Schlägt zurück, wenn ein Bruder sie angreift; sonst flieht sie.</summary>
        public virtual bool FightsBack => IsFighter;

        /// <summary>Läuft vor Gewalt weg; falsch bei Gefesselten.</summary>
        public virtual bool CanFlee(Npc npc)
        {
            return true;
        }

        /// <summary>Meldet der Polizei, was sie sieht. Polizisten tun das immer.</summary>
        public virtual bool ReportsCrimes => false;

        /// <summary>Einmal, wenn die Figur entsteht: Stellung, erste Pausen.</summary>
        public virtual void Prepare(FloorContext c, Npc npc)
        {
        }

        public abstract void Think(FloorContext c, Npc npc);
    }
}
