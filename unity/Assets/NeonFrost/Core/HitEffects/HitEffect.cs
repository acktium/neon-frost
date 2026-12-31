using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.HitEffects
{
    /// <summary>Trägt, was eine Zusatzwirkung über den Treffer oder Einschlag wissen darf.</summary>
    internal readonly struct HitEffectInput
    {
        public readonly int SourceId;
        public readonly SourceSide Side;
        public readonly WeaponDef Weapon;

        /// <summary>Getroffene Figur; bei OnImpact null, wenn Wand, Prop oder Flugende den Einschlag auslöste.</summary>
        public readonly Actor Target;

        public readonly Vec2 Pos;

        /// <summary>Flug- oder Schlagrichtung, Länge 1.</summary>
        public readonly Vec2 Direction;

        /// <summary>Grundschaden des Angriffs mal gedeckelter Boni; Explosionen nehmen ihn als Mittenschaden.</summary>
        public readonly float Damage;

        /// <summary>Wahr, wenn genau dieser Treffer das Ziel getötet hat.</summary>
        public readonly bool Killed;

        /// <summary>Überraschungsfaktor des Angreifers (Tarnung); 1 ohne. Explosionen geben ihn an ihre Treffer weiter.</summary>
        public readonly float AmbushFactor;

        public HitEffectInput(int sourceId, SourceSide side, WeaponDef weapon, Actor target, Vec2 pos, Vec2 direction, float damage,
            bool killed, float ambushFactor = 1f)
        {
            SourceId = sourceId;
            Side = side;
            Weapon = weapon;
            Target = target;
            Pos = pos;
            Direction = direction;
            Damage = damage;
            Killed = killed;
            AmbushFactor = ambushFactor;
        }
    }

    /// <summary>
    /// Basis aller Zusatzwirkungen. onHit läuft in DamageService nach jedem durchgekommenen Treffer an einer Figur,
    /// onImpact in ProjectileSystem einmal, wenn das Geschoss endet. Zustände setzt sie nur über StatusService. Unveränderlich.
    /// </summary>
    internal abstract class HitEffect
    {
        /// <summary>
        /// Schaden an einer Kachel je Treffer. Über 0 gilt die Waffe als Werkzeug: Sie zerlegt auch Wände und verriegelte Türen.
        /// </summary>
        public virtual float TileDamage => 0f;

        /// <summary>
        /// Wahr: Der Waffenschaden steckt ganz in der Wirkung am Einschlag; das Geschoss selbst verletzt niemanden zusätzlich.
        /// </summary>
        public virtual bool ReplacesHitDamage => false;

        public abstract void Apply(FloorContext c, in HitEffectInput input);
    }
}
