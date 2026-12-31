using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Sagt, wozu ein Ding oder eine Figur für einen Hack zählt. Was der gewählte Hack dort nicht bewirken könnte, ist kein
    /// Ziel; so kostet nichts Wirkungsloses Speicher.
    /// </summary>
    internal static class HackKinds
    {
        public static bool IsFigure(HackTargetKind kind)
        {
            return kind == HackTargetKind.Person || kind == HackTargetKind.Armored || kind == HackTargetKind.Psycho
                || kind == HackTargetKind.Boss || kind == HackTargetKind.Robot;
        }

        /// <summary>Nur Robot lässt sich übernehmen; Bosse und Cyberpsychos nie, auch wenn sie Maschinen sind.</summary>
        public static HackTargetKind Of(Npc npc)
        {
            if (!npc.IsStanding || npc.IsAlly || !npc.IsBoss && npc.Faction == Faction.Civil && !npc.Brain.IsProvoked)
            {
                return HackTargetKind.None;
            }

            return npc.IsBoss ? HackTargetKind.Boss
                : npc.Faction == Faction.Psycho ? HackTargetKind.Psycho
                : npc.Body == BodyKind.Robot ? HackTargetKind.Robot
                : npc.Body == BodyKind.Armor ? HackTargetKind.Armored : HackTargetKind.Person;
        }

        public static HackTargetKind Of(FloorState floor, Prop prop, HackProgram program, float mainframeRadiusPx)
        {
            if (prop.IsDestroyed || prop.State.FuseLeft > 0f)
            {
                return HackTargetKind.None;
            }

            bool switchesOff = program == HackProgram.Short || program == HackProgram.Reset;
            bool drains = program == HackProgram.Takeover || program == HackProgram.Reset;
            if (prop.Def.Turret != null)
            {
                bool isFutile = prop.State.AllyLeft > 0f || switchesOff && prop.State.OffLeft > 0f;
                return isFutile ? HackTargetKind.None : HackTargetKind.Turret;
            }

            if (prop.Def.Camera != null)
            {
                return prop.State.OffLeft > 0f ? HackTargetKind.None : HackTargetKind.Camera;
            }

            if (Devices.IsGenerator(prop))
            {
                // Seinen Strom gibt er nur einmal her.
                return program == HackProgram.Takeover && prop.State.UseCount > 0 ? HackTargetKind.None : HackTargetKind.Generator;
            }

            if (prop.Def.Interaction == null || prop.State.IsUsed)
            {
                return HackTargetKind.None;
            }

            switch (prop.Def.Interaction.Kind)
            {
                case PropInteractionKind.Safe:
                    return HackTargetKind.Safe;
                case PropInteractionKind.Terminal:
                    return drains ? HackTargetKind.Terminal : HackTargetKind.None;
                case PropInteractionKind.Atm:
                    return HackTargetKind.Atm;
                case PropInteractionKind.Vending:
                    return HackTargetKind.Vending;
                case PropInteractionKind.Mainframe:
                    return drains || Devices.HasActiveAround(floor, prop.Pos, mainframeRadiusPx)
                        ? HackTargetKind.Mainframe : HackTargetKind.None;
                default:
                    return HackTargetKind.None;
            }
        }

        /// <summary>Wahr, wenn dieser Hack Alarm auslöst oder Krach macht; das steht vorher am Ziel.</summary>
        public static bool IsRisky(HackTargetKind kind, HackProgram program)
        {
            switch (kind)
            {
                case HackTargetKind.Safe:
                case HackTargetKind.Atm:
                    return program == HackProgram.Short || program == HackProgram.Overheat;
                case HackTargetKind.Door:
                case HackTargetKind.Vending:
                    return program == HackProgram.Overheat;
                case HackTargetKind.Mainframe:
                    return program != HackProgram.Short;
                default:
                    return false;
            }
        }
    }
}
