using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Model;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt die Funktionen eines Terminals. Buttons.NextHack schaltet weiter, solange der Bruder davorsteht, und nur zu einer
    /// Funktion, die hier jetzt etwas bewirkt; darum verbraucht niemand ein Terminal umsonst. Das Spiel hält dabei nicht an.
    /// </summary>
    internal static class TerminalService
    {
        private const int ProgramCount = (int)TerminalProgram.Records + 1;
        private const string DecoyNotice = "run.terminal_decoy";

        // Das falsche Signal liegt in der Mitte des Viertels der Karte, das am weitesten entfernt ist.
        private const float NearQuarter = 0.25f;
        private const float FarQuarter = 0.75f;

        /// <summary>Angebot der gewählten Funktion; Count nennt, wie viele Türen oder Geschütze sie trifft.</summary>
        public static ServiceOffer Offer(FloorContext c, Player player, Prop prop, float seconds)
        {
            bool isHacked = seconds < prop.Def.Interaction.HoldSeconds;
            switch (ProgramOf(c, player, prop))
            {
                case TerminalProgram.Doors:
                    return new ServiceOffer("stations.terminal_doors", 0, seconds, count: CountDoors(c, prop));
                case TerminalProgram.Turrets:
                    return new ServiceOffer("stations.terminal_turrets", 0, seconds, count: CountTurrets(c, prop));
                case TerminalProgram.Decoy:
                    return new ServiceOffer("stations.terminal_decoy", 0, seconds);
                case TerminalProgram.Records:
                    return new ServiceOffer("stations.terminal_records", 0, seconds);
                default:
                    return new ServiceOffer(isHacked ? "stations.terminal_hack" : "stations.terminal", 0, seconds);
            }
        }

        /// <summary>Gewählte Funktion; ist sie hier nicht möglich, die erste, die immer geht.</summary>
        public static TerminalProgram ProgramOf(FloorContext c, Player player, Prop prop)
        {
            return IsPossible(c, prop, player.Interaction.Program) ? player.Interaction.Program : TerminalProgram.Sensors;
        }

        /// <summary>Gibt es an diesem Terminal gerade mehr als eine Funktion?</summary>
        public static bool HasChoice(FloorContext c, Prop prop)
        {
            return Next(c, prop, TerminalProgram.Sensors) != TerminalProgram.Sensors;
        }

        /// <summary>
        /// Terminal, das die Aktionstaste dieses Bruders gerade meint; null ohne. Gilt auch, bevor er sie drückt:
        /// Interaction.TargetId ist nur während des Haltens gesetzt.
        /// </summary>
        public static Prop TerminalOf(FloorContext c, Player player)
        {
            Prop prop = InteractionList.TryFind(c, player, out InteractionTarget target) ? c.Floor.FindProp(target.Id) : null;
            return prop?.Def.Interaction != null && prop.Def.Interaction.Kind == PropInteractionKind.Terminal ? prop : null;
        }

        /// <summary>
        /// Schaltet auf Knopfdruck weiter. Fällt die gewählte Funktion mitten im Halten weg, beginnt das Halten erst nach dem
        /// Loslassen neu: Niemand löst aus Versehen eine andere aus.
        /// </summary>
        public static void Step(FloorContext c, Player player)
        {
            Prop prop = TerminalOf(c, player);
            if (prop == null)
            {
                return;
            }

            TerminalProgram before = player.Interaction.Program;
            TerminalProgram now = ProgramOf(c, player, prop);
            now = player.Input.IsPressed(Buttons.NextHack) ? Next(c, prop, now) : now;
            if (now == before)
            {
                return;
            }

            player.Interaction.Program = now;
            player.Interaction.HeldSeconds = 0f;
            player.Interaction.IsTapped = false;
            player.Interaction.DoneId = player.Input.IsHeld(Buttons.Interact) ? prop.Id : player.Interaction.DoneId;
        }

        /// <summary>Führt die gewählte Funktion aus; Credits und Geheimraum gibt StationDevices bei jeder.</summary>
        public static void Run(FloorContext c, Player player, Prop prop, bool isHacked)
        {
            TerminalTuning tuning = c.Tuning.Terminal;
            switch (ProgramOf(c, player, prop))
            {
                case TerminalProgram.Doors:
                    DoorActions.UnlockAround(c, prop.Pos, tuning.DoorRadiusPx, player.Id);
                    break;
                case TerminalProgram.Turrets:
                    TakeTurrets(c, player, prop);
                    break;
                case TerminalProgram.Decoy:
                    PoliceKnowledge.Mislead(c, FarthestQuarter(c, prop.Pos), tuning.DecoySeconds);
                    AlarmPatrol.Redirect(c);
                    c.Emit(new SimEvent(SimEventKind.Notice, player.Id, amount: 2f, key: DecoyNotice));
                    break;
                case TerminalProgram.Records:
                    AlarmPolice.LoseStar(c);
                    break;
                default:
                    SwitchSensorsOff(c, player, prop, isHacked);
                    break;
            }
        }

        private static TerminalProgram Next(FloorContext c, Prop prop, TerminalProgram from)
        {
            for (int i = 1; i < ProgramCount; i++)
            {
                var program = (TerminalProgram)(((int)from + i) % ProgramCount);
                if (IsPossible(c, prop, program))
                {
                    return program;
                }
            }

            return from;
        }

        private static bool IsPossible(FloorContext c, Prop prop, TerminalProgram program)
        {
            switch (program)
            {
                case TerminalProgram.Doors:
                    return CountDoors(c, prop) > 0;
                case TerminalProgram.Turrets:
                    return CountTurrets(c, prop) > 0;
                case TerminalProgram.Decoy:
                    // Wer gerade gesehen wird, dem hilft kein falsches Signal.
                    return c.Run.Wanted.Stars > 0 && !c.Floor.Police.IsSeeingBrothers;
                case TerminalProgram.Records:
                    return c.Run.Wanted.Stars > 0;
                default:
                    return true;
            }
        }

        private static int CountDoors(FloorContext c, Prop prop)
        {
            int count = 0;
            foreach (Door door in c.Floor.DoorList)
            {
                bool isNear = Geometry.CircleOverlapsRect(prop.Pos, c.Tuning.Terminal.DoorRadiusPx,
                    c.Map.RectOf(door.TileX, door.TileY));
                count += door.State.IsLocked && !door.State.IsDestroyed && isNear ? 1 : 0;
            }

            return count;
        }

        private static int CountTurrets(FloorContext c, Prop prop)
        {
            int count = 0;
            foreach (Prop device in c.Floor.PropList)
            {
                count += IsTurretNear(c, prop, device) ? 1 : 0;
            }

            return count;
        }

        private static void TakeTurrets(FloorContext c, Player player, Prop prop)
        {
            TerminalTuning tuning = c.Tuning.Terminal;
            foreach (Prop device in c.Floor.PropList)
            {
                if (IsTurretNear(c, prop, device))
                {
                    Devices.TakeOver(c, device, tuning.TurretSeconds, tuning.TurretRestSeconds, player.Id);
                }
            }
        }

        private static bool IsTurretNear(FloorContext c, Prop prop, Prop device)
        {
            return device.Def.Turret != null && !device.IsDestroyed && device.State.AllyLeft <= 0f
                && Vec2.Distance(device.Pos, prop.Pos) <= c.Tuning.Terminal.TurretRadiusPx;
        }

        private static void SwitchSensorsOff(FloorContext c, Player player, Prop prop, bool isHacked)
        {
            EconomyTuning economy = c.Tuning.Economy;
            foreach (Prop device in c.Floor.PropList)
            {
                bool isDevice = device.Def.Camera != null || device.Def.Turret != null;
                if (!isDevice || device.IsDestroyed || !isHacked && Vec2.Distance(device.Pos, prop.Pos) > economy.TerminalRadiusPx)
                {
                    continue;
                }

                Devices.SwitchOff(c, device, economy.TerminalOffSeconds, player.Id);
                device.State.Plan = null;
            }
        }

        private static Vec2 FarthestQuarter(FloorContext c, Vec2 from)
        {
            RectF map = c.Map.Bounds;
            return new Vec2(map.X + map.Width * (from.X < map.Center.X ? FarQuarter : NearQuarter),
                map.Y + map.Height * (from.Y < map.Center.Y ? FarQuarter : NearQuarter));
        }
    }
}
