using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Schadensregeln rund um Cyberpsychos. Jeder Schutz hat ein Gegenmittel: Nahkampf trifft auch im Ausweichsprint, und
    /// gegen die schwere Panzerung helfen Explosionen und Strom. Brand und andere Nachwirkungen gehen immer durch.
    /// </summary>
    internal static class PsychoArmor
    {
        /// <summary>Faktor auf einen Treffer an dieser Figur; 1, wenn kein Cyberpsycho beteiligt ist.</summary>
        public static float DamageFactor(FloorContext c, Npc target, in HitRequest request)
        {
            return FromPsycho(c, target, request) * AgainstPsycho(c, target, request);
        }

        private static float FromPsycho(FloorContext c, Npc target, in HitRequest request)
        {
            bool isResident = target.Faction == Faction.Civil || target.Brain.Mood == NpcMood.Flee;
            return isResident && c.Floor.FindNpc(request.SourceId) is Npc source && source.Faction == Faction.Psycho
                ? c.Tuning.Psycho.CivilianDamageFactor : 1f;
        }

        private static float AgainstPsycho(FloorContext c, Npc target, in HitRequest request)
        {
            if (target.Origin.PsychoAbility.Length == 0 || (request.Flags & HitFlags.OverTime) != 0)
            {
                return 1f;
            }

            PsychoAbilityDef ability = c.Tuning.Psycho.Abilities[target.Origin.PsychoAbility];
            bool isProtected = ability.SprintSeconds > 0f
                ? target.Brain.SpecialLeft > 0f && (request.Flags & HitFlags.Melee) == 0
                : request.Type != DamageType.Explosive && request.Type != DamageType.Shock;
            return isProtected ? ability.DamageTakenFactor : 1f;
        }
    }
}
