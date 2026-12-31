using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>Schneidet, solange die Taste gehalten wird. Dauerbetrieb überhitzt die Säge; die Hitze führt WeaponSystem.</summary>
    internal sealed class MeleeSawAttack : Attack
    {
        private readonly float reachPx;
        private readonly float halfAngle;
        private readonly float heatSeconds;
        private readonly float lockSeconds;
        private readonly float coolPerSecond;
        private readonly string sprite;

        public MeleeSawAttack(FieldReader r)
        {
            reachPx = r.Float("reachPx", 20f, 150f, "Reichweite ab Körpermitte");
            halfAngle = r.Float("arcDegrees", 20f, 360f, "ganzer Winkel des Schnitts") * MathUtil.DegreesToRadians * 0.5f;
            heatSeconds = r.Float("heatSeconds", 0.5f, 10f, "Dauerbetrieb bis zur Überhitzung");
            lockSeconds = r.Float("lockSeconds", 0f, 10f, "Zwangspause nach der Überhitzung");
            coolPerSecond = r.Float("coolPerSecond", 0f, 5f,
                "abgebaute Hitze je Sekunde Pause, gemessen in Sekunden Dauerbetrieb");
            sprite = r.Key("sprite", ContentKinds.Sprites, "Bild des Schnitts");
        }

        public override float HeatSeconds => heatSeconds;
        public override float HeatLockSeconds => lockSeconds;
        public override float HeatCoolPerSecond => coolPerSecond;
        public override float RangePx => reachPx;

        /// <summary>Bild des Schnitts; die Darstellung findet es über die Waffe.</summary>
        public string Sprite => sprite;

        public override AttackPlan CreatePlan(int sourceId, int targetId, EnemyShotDef shot, float windupSeconds, float lockSeconds)
        {
            return new AttackPlan(sourceId, targetId, AttackRightKind.Melee, AttackShape.Sector, windupSeconds, lockSeconds)
            {
                LengthPx = reachPx,
                HalfAngle = halfAngle
            };
        }

        public override void Execute(FloorContext c, in AttackUse use)
        {
            MeleeSweep.Execute(c, use, reachPx, halfAngle);
        }
    }
}
