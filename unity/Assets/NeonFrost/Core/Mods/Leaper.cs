using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Sprungbeine: Nahkämpfer springen heran, Schützen seitlich weg. Der Sprung selbst trifft nicht; wer landet, muss seinen
    /// Angriff wie jeder andere ansagen.
    /// </summary>
    internal sealed class Leaper : Passive
    {
        // Richtung des Sprungs eines Schützen: halb zurück, sonst zur Seite; zusammen etwa Länge 1.
        private const float BackShare = 0.5f;
        private const float SideShare = 0.85f;

        private const float SoundLevel = 1f;

        private readonly float cooldownSeconds;
        private readonly float meleeMinPx;
        private readonly float meleeMaxPx;
        private readonly float rangedBelowPx;
        private readonly float meleeLeapPxPerSecond;
        private readonly float rangedLeapPxPerSecond;
        private readonly float landingPauseSeconds;

        public Leaper(FieldReader r)
        {
            cooldownSeconds = r.Float("cooldownSeconds", 1f, 30f, "Abstand der Sprünge");
            meleeMinPx = r.Float("meleeMinPx", 0f, 600f, "kleinste Entfernung für den Sprung eines Nahkämpfers");
            meleeMaxPx = r.Float("meleeMaxPx", 0f, 600f, "größte Entfernung für den Sprung eines Nahkämpfers");
            rangedBelowPx = r.Float("rangedBelowPx", 0f, 600f, "Schützen springen weg, wenn ein Bruder näher ist");
            meleeLeapPxPerSecond = r.Float("meleeLeapPxPerSecond", 50f, 1500f, "Sprungtempo eines Nahkämpfers");
            rangedLeapPxPerSecond = r.Float("rangedLeapPxPerSecond", 50f, 1500f, "Sprungtempo eines Schützen");
            landingPauseSeconds = r.Float("landingPauseSeconds", 0f, 5f, "so lange nach dem Landen beginnt keine Ansage");
        }

        public override void Step(FloorContext c, Actor owner, PassiveSlot slot)
        {
            slot.Timer = MathF.Max(0f, slot.Timer - c.Dt);
            if (slot.Timer > 0f || !(owner is Npc npc) || !IsReady(npc) || !(c.Floor.FindActor(npc.Brain.TargetId) is Actor target)
                || !target.IsStanding)
            {
                return;
            }

            Vec2 offset = target.Pos - npc.Pos;
            float distance = offset.Length;
            bool isRanged = npc.Enemy.Attack.Shot != null;
            bool wants = isRanged ? distance < rangedBelowPx : distance > meleeMinPx && distance < meleeMaxPx;
            if (!wants || distance <= 0f || !LineOfSight.IsClear(c.Floor, npc.Pos, target.Pos))
            {
                return;
            }

            Vec2 toTarget = offset / distance;
            npc.Knockback = isRanged
                ? (toTarget * -BackShare + toTarget.Perpendicular * (SideShare * npc.Brain.StrafeSign)) * rangedLeapPxPerSecond
                : toTarget * meleeLeapPxPerSecond;
            npc.Brain.AttackPauseLeft = MathF.Max(npc.Brain.AttackPauseLeft, landingPauseSeconds);
            slot.Timer = cooldownSeconds;
            c.Emit(new SimEvent(SimEventKind.Sound, npc.Id, pos: npc.Pos, amount: SoundLevel, key: "ability_dash"));
        }

        private static bool IsReady(Npc npc)
        {
            return npc.IsStanding && !npc.Status.IsDisabled && npc.Brain.Mood == NpcMood.Combat && npc.Brain.Plan == null
                && npc.Brain.ReactionLeft <= 0f && npc.Enemy != null && npc.Enemy.Attack != null;
        }
    }
}
