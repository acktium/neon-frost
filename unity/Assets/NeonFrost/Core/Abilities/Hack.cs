using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Fernhack mit vier Programmen: wirkt das gewählte auf genau das eine markierte Ziel in Blickrichtung, bezahlt mit
    /// Speicher. Ohne Ziel oder ohne genug Speicher geschieht nichts und es läuft keine Abklingzeit. Buttons.NextHack schaltet
    /// weiter, außer vor einem Terminal (dort wählt die Taste dessen Funktion), auch während die Fähigkeit lädt.
    /// </summary>
    internal sealed class Hack : Ability
    {
        private const int ProgramCount = (int)HackProgram.Reset + 1;

        private readonly HackReach reach;
        private readonly float memoryMax;
        private readonly float memoryPerSecond;
        private readonly HackCosts costs;
        private readonly HackFigures figures;
        private readonly HackDevices devices;

        public Hack(FieldReader r)
        {
            float rangePx = r.Float("rangePx", 50f, 1000f, "Reichweite mit Sichtlinie");
            float coneRadians = r.Float("coneRadians", 0.05f, 3.14f, "halber Öffnungswinkel, in dem ein Ziel zählt");
            float closeRangePx = r.Float("closeRangePx", 0f, 500f, "näher muss man nicht genau hinsehen");
            memoryMax = r.Float("memoryMax", 1f, 50f, "Speicher für Hacks (RAM)");
            memoryPerSecond = r.Float("memoryPerSecond", 0f, 10f, "Speicher, der je Sekunde nachlädt");
            costs = new HackCosts(r.Object("memoryCosts", "Speicherkosten je Zielart"));
            figures = new HackFigures(r.Object("figures", "Wirkung der vier Hacks an Figuren"));
            devices = new HackDevices(r.Object("devices", "Wirkung der vier Hacks an Türen und Geräten"));
            reach = new HackReach(rangePx, coneRadians, closeRangePx, devices.MainframeRadiusPx);
        }

        public override string Refusal(FloorState floor, Player player)
        {
            HackProgram program = player.Ability.HackProgram;
            if (!HackTargeting.TryFind(floor, player, reach, program, out HackTarget target))
            {
                return RefusalKeys.NoHackTarget;
            }

            if (target.Kind == HackTargetKind.Boss && HackFigures.IsFutile(floor.FindNpc(target.Id), program))
            {
                return RefusalKeys.BossImmune;
            }

            // Vor dem ersten Schritt der Ebene ist der Speicher noch nicht angelegt; er beginnt voll.
            float memory = player.Ability.MemoryMax > 0f ? player.Ability.Memory : memoryMax;
            return costs.Of(target.Kind, program) > memory ? RefusalKeys.NotEnoughMemory : null;
        }

        public override void Execute(FloorContext c, Player player)
        {
            HackProgram program = player.Ability.HackProgram;
            if (!HackTargeting.TryFind(c.Floor, player, reach, program, out HackTarget target))
            {
                return;
            }

            player.Ability.Memory = MathF.Max(0f, player.Ability.Memory - costs.Of(target.Kind, program));
            Vec2 way = target.Pos - player.Pos;
            c.Emit(new SimEvent(SimEventKind.AbilityUsed, player.Id, target.Id, player.Pos, way.Normalized, way.Length,
                key: player.Class.Id));
            if (HackKinds.IsFigure(target.Kind))
            {
                figures.Apply(c, player, c.Floor.FindNpc(target.Id), target.Kind, program);
            }
            else if (target.Kind == HackTargetKind.Door)
            {
                devices.OpenDoor(c, player, FindDoor(c.Floor, target.Id), program);
            }
            else
            {
                devices.Apply(c, player, c.Floor.FindProp(target.Id), target.Kind, program);
            }
        }

        public override void Step(FloorContext c, Player player)
        {
            AbilityState state = player.Ability;
            if (state.MemoryMax != memoryMax)
            {
                state.MemoryMax = memoryMax;
                state.Memory = memoryMax;
            }

            state.Memory = MathF.Min(memoryMax, state.Memory + memoryPerSecond * c.Dt);
            if (player.IsStanding && player.Input.IsPressed(Buttons.NextHack) && !IsAtTerminalWithChoice(c, player))
            {
                state.HackProgram = (HackProgram)(((int)state.HackProgram + 1) % ProgramCount);
                c.Emit(new SimEvent(SimEventKind.HackChanged, player.Id, pos: player.Pos, amount: (int)state.HackProgram));
            }

            bool isFound = HackTargeting.TryFind(c.Floor, player, reach, state.HackProgram, out HackTarget target);
            state.HackKind = target.Kind;
            state.HackTargetId = target.Id;
            state.HackPos = target.Pos;
            state.HackCost = isFound ? costs.Of(target.Kind, state.HackProgram) : 0f;
            state.IsHackRisky = isFound && HackKinds.IsRisky(target.Kind, state.HackProgram);
        }

        // Dort wechselt dieselbe Taste die Funktion des Terminals.
        private static bool IsAtTerminalWithChoice(FloorContext c, Player player)
        {
            Prop terminal = TerminalService.TerminalOf(c, player);
            return terminal != null && TerminalService.HasChoice(c, terminal);
        }

        private static Door FindDoor(FloorState floor, int id)
        {
            foreach (Door door in floor.DoorList)
            {
                if (door.Id == id)
                {
                    return door;
                }
            }

            throw new InvalidOperationException("Tür " + id + " gibt es nicht.");
        }
    }
}
