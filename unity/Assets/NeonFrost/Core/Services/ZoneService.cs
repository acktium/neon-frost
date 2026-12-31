using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>Beschreibt einen Einschlag, sofort oder angekündigt.</summary>
    internal struct BlastRequest
    {
        public Vec2 Pos;

        /// <summary>Radius in Pixeln, Boni eingerechnet.</summary>
        public float Radius;

        /// <summary>Schaden in der Mitte; am Rand gilt explosionEdgeDamageFactor.</summary>
        public float Damage;

        public int SourceId;
        public SourceSide Side;

        /// <summary>Auslösende Waffe oder null.</summary>
        public WeaponDef Weapon;

        /// <summary>Sekunden bis zum Einschlag; über 0 ist er am Boden zu sehen (Mörser, Boss-Geschenke). 0 heißt: sofort.</summary>
        public float FuseSeconds;

        /// <summary>Rückstoß in der Mitte in Pixel je Sekunde; 0 heißt: Wert aus tuning/combat.</summary>
        public float Knockback;

        /// <summary>Verschont Wände, Türen und Props.</summary>
        public bool SparesWorld;

        // Die Bescherung beschädigt nur bei einem Teil der Explosionen Wände, Props aber immer.
        /// <summary>Verschont Wände und Türen, nicht aber Props.</summary>
        public bool SparesTiles;

        // Ein Schuss aus der Tarnung überrascht auch, wenn er explodiert.
        /// <summary>Überraschungsfaktor des Angreifers; 0 oder 1 ohne.</summary>
        public float AmbushFactor;
    }

    /// <summary>
    /// Der einzige Weg zu Explosion und Feuer. Beides wartet als Zone; ZoneSystem lässt sie wirken. Eine Explosion, die eine
    /// weitere auslöst, wirkt erst im nächsten Schritt: Kettenreaktionen laufen nie rekursiv.
    /// </summary>
    internal static class ZoneService
    {
        public static Zone Explode(FloorContext c, in BlastRequest request)
        {
            var zone = new Zone(c.Floor.NextId(), ZoneEffect.Blast) { Pos = request.Pos, Radius = request.Radius };
            ZoneState state = zone.State;
            state.SourceId = request.SourceId;
            state.Side = request.Side;
            state.Weapon = request.Weapon;
            state.Damage = request.Damage;
            state.FuseLeft = request.FuseSeconds;
            state.FuseTotal = request.FuseSeconds;
            state.KnockbackPxPerSecond = request.Knockback > 0f
                ? request.Knockback
                : c.Tuning.Combat.ExplosionKnockbackPxPerSecond;
            state.DamagesWorld = !request.SparesWorld;
            state.DamagesTiles = !request.SparesWorld && !request.SparesTiles;
            state.AmbushFactor = request.AmbushFactor;
            c.Floor.NewZones.Add(zone);
            return zone;
        }

        /// <summary>Legt einen Feuerteppich; Schaden und Takt stehen in tuning/combat.</summary>
        public static Zone StartFire(FloorContext c, Vec2 pos, float radius, float seconds, int sourceId, SourceSide side)
        {
            var zone = new Zone(c.Floor.NextId(), ZoneEffect.Fire) { Pos = pos, Radius = radius };
            zone.State.SourceId = sourceId;
            zone.State.Side = side;
            zone.State.SecondsLeft = seconds;
            zone.State.Damage = c.Tuning.Combat.FireZoneTickDamage;
            c.Floor.NewZones.Add(zone);
            c.Emit(new Api.SimEvent(Api.SimEventKind.FireStarted, sourceId, pos: pos, amount: radius, amount2: seconds));
            return zone;
        }
    }
}
