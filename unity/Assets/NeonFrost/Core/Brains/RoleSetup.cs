using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>Gibt Figuren mit besonderer Rolle beim Erzeugen ihre Werte: Cyberpsychos und Zielpersonen halten mehr aus.</summary>
    internal static class RoleSetup
    {
        public static void Apply(FloorContext c, Npc npc)
        {
            if (npc.Origin.Role == SpawnRole.Target)
            {
                // Eine Zielperson hält mehr aus als ihresgleichen, damit der Auftrag ein kleiner Kampf ist.
                float health = npc.MaxHealth * c.Tuning.Enemies.TargetHealthFactor;
                HealService.Initialize(npc, health, health, npc.Shield, npc.MaxShield);
            }
            else if (npc.Origin.Role == SpawnRole.Psycho)
            {
                PsychoTuning tuning = c.Tuning.Psycho;
                float health = (tuning.Health + tuning.HealthPerFloor * c.Floor.Number) * (c.Run.IsSolo ? tuning.SoloHealthFactor : 1f);
                HealService.Initialize(npc, health, health, npc.Shield, npc.MaxShield);
                npc.SpeedPxPerSecond *= tuning.SpeedFactor;
                npc.DamageFactor *= tuning.DamageFactor;
                npc.SightPx = tuning.SightPx;
                npc.Brain.SpecialCooldown = c.Ai.Range(tuning.FirstAbilityMinSeconds, tuning.FirstAbilityMaxSeconds);
            }
        }
    }
}
