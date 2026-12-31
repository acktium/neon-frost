using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Mods;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Legt Dauerwirkungen an und ruft ihre Haken. Ist ein Baustein nur geplant, steht das in FloorState.NotProgrammed;
    /// der übrige Teil von Klasse, Implantat oder Affix gilt trotzdem.
    /// </summary>
    internal static class PassiveService
    {
        /// <param name="source">Kennung der Klasse, des Implantats oder Affixes.</param>
        /// <param name="sourceName">Anzeigename für den Rechenweg.</param>
        /// <param name="isNew">Falsch beim Wiederaufbau zu Beginn einer Ebene: Einmalige Geschenke gibt es dann nicht noch einmal.</param>
        public static void Install(FloorContext c, Actor owner, string source, string sourceName, IReadOnlyList<BlockSpec> specs,
            bool isNew)
        {
            foreach (BlockSpec spec in specs)
            {
                Passive block = c.Blocks.Passive(spec);
                if (block == null)
                {
                    NotProgrammed.Add(c.Floor, source, spec);
                    continue;
                }

                var slot = new PassiveSlot(source, block) { SourceName = sourceName };
                owner.Passives.SlotList.Add(slot);
                block.Install(c, owner, slot, isNew);
            }
        }

        /// <summary>Baut ein Implantat ein; doppelt geht nicht.</summary>
        public static void InstallMod(FloorContext c, Player player, ModDef mod, bool isNew)
        {
            if (player.Mods.Has(mod.Id))
            {
                return;
            }

            player.Mods.ModList.Add(mod.Id);
            Install(c, player, mod.Id, mod.Name, mod.Passives, isNew);
            if (isNew)
            {
                c.Run.Statistics.Implants++;
                c.Emit(new SimEvent(SimEventKind.ModInstalled, player.Id, pos: player.Pos, key: mod.Id));
            }
        }

        /// <summary>Trägt Dauerwirkungen und, bei Brüdern, das Tempo des Tarnfelds ein.</summary>
        public static void Contribute(StatSheet sheet, FloorState floor, Actor owner)
        {
            if (sheet.Stat == Stat.MoveSpeed && owner is Player player && player.Ability.CloakSpeedFactor != 1f)
            {
                sheet.Multiply(StatSourceKind.Temporary, player.Class.AbilityName, player.Ability.CloakSpeedFactor);
            }

            List<PassiveSlot> slots = owner.Passives.SlotList;
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Block.Contribute(sheet, floor, owner, slots[i]);
            }
        }

        public static void Step(FloorContext c, Actor owner)
        {
            List<PassiveSlot> slots = owner.Passives.SlotList;
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Block.Step(c, owner, slots[i]);
            }
        }

        /// <summary>Ruft nach einem Treffer erst die Wirkungen des Angreifers, dann die des Getroffenen.</summary>
        public static void AfterHit(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            Actor source = c.Floor.FindActor(request.SourceId);
            if (source != null && source.Id != target.Id)
            {
                List<PassiveSlot> dealt = source.Passives.SlotList;
                for (int i = 0; i < dealt.Count; i++)
                {
                    dealt[i].Block.AfterHitDealt(c, source, dealt[i], target, request, result);
                }
            }

            List<PassiveSlot> taken = target.Passives.SlotList;
            for (int i = 0; i < taken.Count; i++)
            {
                taken[i].Block.AfterHitTaken(c, target, taken[i], request, result);
            }
        }

        /// <summary>Ob eine Wirkung den Treffer ganz abhält, etwa eigenes Feuer beim Feuerwerker.</summary>
        public static bool Blocks(Actor owner, in HitRequest request)
        {
            List<PassiveSlot> slots = owner.Passives.SlotList;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Block.Blocks(owner, slots[i], request))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Fragt der Reihe nach, ob eine Wirkung den Träger vor dem Ende rettet; die erste gewinnt.</summary>
        public static bool TrySave(FloorContext c, Actor owner)
        {
            List<PassiveSlot> slots = owner.Passives.SlotList;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Block.TrySave(c, owner, slots[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Einmal je Toten, aus DeathSystem: Haken des Toten und dessen, der ihn getötet hat.</summary>
        public static void AfterDeath(FloorContext c, Npc victim)
        {
            List<PassiveSlot> own = victim.Passives.SlotList;
            for (int i = 0; i < own.Count; i++)
            {
                own[i].Block.AfterDeath(c, victim, own[i]);
            }

            Actor killer = c.Floor.FindActor(victim.KilledBy);
            if (killer == null)
            {
                return;
            }

            List<PassiveSlot> slots = killer.Passives.SlotList;
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Block.AfterKill(c, killer, slots[i], victim);
            }
        }
    }

    /// <summary>Vermerkt Inhalte mit nur geplantem Baustein, jeden einmal je Ebene.</summary>
    internal static class NotProgrammed
    {
        public static void Add(FloorState floor, string owner, BlockSpec spec)
        {
            string line = owner + ": " + BlockFamilyNames.Of(spec.Family) + " " + spec.TypeName;
            if (!floor.NotProgrammedList.Contains(line))
            {
                floor.NotProgrammedList.Add(line);
            }
        }
    }
}
