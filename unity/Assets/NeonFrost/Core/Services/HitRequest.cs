using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Beschreibt einen Treffer, bevor er verrechnet ist. Der Absender trägt ein, was vom Angriff kommt;
    /// alles, was vom Ziel kommt, rechnet DamageService. Nicht gesetzte Faktoren (0) gelten als 1.
    /// </summary>
    internal struct HitRequest
    {
        /// <summary>Schaden, den nichts übersteht: für alles, was sicher brechen oder sterben soll.</summary>
        public const float Overkill = 99999f;

        /// <summary>Verursacher; 0 bei Umwelt.</summary>
        public int SourceId;

        public SourceSide Side;

        /// <summary>Grundschaden, bei Gegnern schon mit allen Gegnerfaktoren.</summary>
        public float Damage;

        public DamageType Type;

        /// <summary>Produkt aller Angriffsboni einschließlich Krit und Sprunghieb. Gedeckelt wird erst hier (maxDamageFactor).</summary>
        public float BonusFactor;

        /// <summary>Überraschungsfaktor des Angreifers: Tarnung, Hinterhalt. Es gilt nur der höchste aller Überraschungsfaktoren.</summary>
        public float AmbushFactor;

        /// <summary>Melee, Explosion, OverTime, Crit, Leap, Deflected. Die übrigen setzt DamageService.</summary>
        public HitFlags Flags;

        /// <summary>Ort des Treffers in Weltpixeln.</summary>
        public Vec2 Pos;

        /// <summary>Stoßrichtung, Länge 1 oder 0.</summary>
        public Vec2 Direction;

        /// <summary>Rückstoß in Pixel je Sekunde vor Körper- und Schadensfaktor.</summary>
        public float Knockback;

        /// <summary>Waffe, deren onHit-Wirkungen gelten; null ohne.</summary>
        public WeaponDef Weapon;
    }

    /// <summary>Sagt, was aus einem Treffer wurde.</summary>
    internal readonly struct HitResult
    {
        public readonly float HealthLost;
        public readonly float ShieldLost;

        /// <summary>
        /// Kennzeichen des Treffers samt Ergebnis: Strong, Weak, Surprise, Shielded, Lethal, Friendly, Invulnerable,
        /// Immune.
        /// </summary>
        public readonly HitFlags Flags;

        public HitResult(float healthLost, float shieldLost, HitFlags flags)
        {
            HealthLost = healthLost;
            ShieldLost = shieldLost;
            Flags = flags;
        }

        /// <summary>Es kam etwas an, und sei es am Schild.</summary>
        public bool IsApplied => HealthLost > 0f || ShieldLost > 0f;

        /// <summary>Der Treffer hat das Ziel getötet oder umgeworfen.</summary>
        public bool IsLethal => (Flags & HitFlags.Lethal) != 0;

        public static HitResult Nothing(HitFlags reason)
        {
            return new HitResult(0f, 0f, reason);
        }
    }
}
