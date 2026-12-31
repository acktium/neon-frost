using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>
    /// Trägt alles, was ein einzelner Angriff braucht. Wer angreift (WeaponSystem, Brain, Geschütz), rechnet vorher aus,
    /// was vom Angreifer kommt; der Baustein fragt nie, ob ein Bruder oder ein Gegner dahintersteht.
    /// </summary>
    internal struct AttackUse
    {
        /// <summary>Kennung des Angreifers (Figur oder Geschütz).</summary>
        public int SourceId;

        public SourceSide Side;
        public WeaponDef Weapon;

        /// <summary>Körpermitte des Angreifers; der Baustein sucht die Mündung selbst.</summary>
        public Vec2 Origin;

        /// <summary>Richtung, Länge 1.</summary>
        public Vec2 Direction;

        /// <summary>Grundschaden je Treffer, bei Gegnern schon mit allen Gegnerfaktoren.</summary>
        public float Damage;

        /// <summary>Angriffsboni ohne Deckel, Krit und Sprunghieb eingerechnet; 1 ohne.</summary>
        public float BonusFactor;

        /// <summary>Überraschungsfaktor aus der Tarnung; 1 ohne.</summary>
        public float AmbushFactor;

        /// <summary>Crit und Leap, falls zutreffend.</summary>
        public HitFlags Flags;

        /// <summary>Faktor auf die Reichweite von Nahkampfwaffen.</summary>
        public float ReachFactor;

        /// <summary>Rückstoß in Pixel je Sekunde, Boni eingerechnet.</summary>
        public float Knockback;

        /// <summary>Zusätzliche Abpraller für Geschosse, die selbst keine haben.</summary>
        public int ExtraBounces;

        /// <summary>Eigene Schusswerte eines Gegners; null bei Brüdern und im Nahkampf.</summary>
        public EnemyShotDef Shot;

        /// <summary>Angesagte Fläche; null bei Brüdern. Ist sie da, trifft der Angriff genau dort und nirgends sonst.</summary>
        public AttackPlan Plan;
    }

    /// <summary>
    /// Basis aller Waffenverhalten: was geschieht, wenn die Waffe auslöst. Rate, Magazin, Nachladen und Aufladen führt
    /// WeaponSystem; Schaden, Rückstoß und Lärm stehen an der WeaponDef. Unveränderlich.
    /// </summary>
    internal abstract class Attack
    {
        /// <summary>Sekunden Aufladen oder Anlaufen, bevor der erste Schuss fällt.</summary>
        public virtual float ChargeSeconds => 0f;

        /// <summary>Tempofaktor des Trägers beim Aufladen und Feuern.</summary>
        public virtual float ChargeSpeedFactor => 1f;

        /// <summary>Wahr: Nach jedem Schuss muss neu aufgeladen werden (Railgun). Falsch: läuft weiter (Minigun).</summary>
        public virtual bool ChargesEveryShot => false;

        /// <summary>Wehrt Kugeln ab, solange der Schwung sichtbar ist.</summary>
        public virtual bool DeflectsBullets => false;

        /// <summary>Sekunden Dauerbetrieb bis zur Überhitzung; 0 heißt: überhitzt nie.</summary>
        public virtual float HeatSeconds => 0f;

        /// <summary>Zwangspause nach der Überhitzung in Sekunden.</summary>
        public virtual float HeatLockSeconds => 0f;

        /// <summary>Abgebaute Hitze je Sekunde Pause.</summary>
        public virtual float HeatCoolPerSecond => 0f;

        /// <summary>Reichweite in Pixeln ab der Körpermitte, für Gegner, Bot und Vorschau.</summary>
        public abstract float RangePx { get; }

        /// <summary>
        /// Füllt Form, Länge und Breite einer Ansage; Ort und Richtung führt AttackDirector. Execute muss dieselbe Fläche treffen.
        /// </summary>
        public abstract AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds, float lockSeconds);

        /// <summary>Löst einmal aus: erzeugt Geschosse oder trifft sofort und meldet Shot oder Swing.</summary>
        public abstract void Execute(FloorContext c, in AttackUse use);
    }
}
