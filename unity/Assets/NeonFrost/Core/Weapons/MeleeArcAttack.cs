using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Weapons
{
    /// <summary>Schwingt im Halbkreis und trifft jede Figur darin einmal; die der Brüder treffen auch Props und Kacheln.</summary>
    internal sealed class MeleeArcAttack : Attack
    {
        private readonly float reachPx;
        private readonly float halfAngle;
        private readonly bool deflectsBullets;
        private readonly string sprite;

        public MeleeArcAttack(FieldReader r)
        {
            reachPx = r.Float("reachPx", 20f, 150f, "Reichweite ab Körpermitte");
            halfAngle = r.Float("arcDegrees", 20f, 360f, "ganzer Winkel des Schwungs") * MathUtil.DegreesToRadians * 0.5f;
            deflectsBullets = r.BoolOr("deflectsBullets", false, "wehrt Kugeln während des Schwungs ab");
            sprite = r.Key("sprite", ContentKinds.Sprites, "Bild des Schwungs");
        }

        public override bool DeflectsBullets => deflectsBullets;
        public override float RangePx => reachPx;

        /// <summary>Bild des Schwungs; die Darstellung findet es über die Waffe.</summary>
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
