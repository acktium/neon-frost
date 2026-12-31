using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Wirkt die vier Hacks an Türen und Geräten. Wo Alarm oder Lärm folgt, sagt es HackKinds.IsRisky vorher an.</summary>
    internal sealed class HackDevices
    {
        private readonly float turretAllySeconds;
        private readonly float turretRestSeconds;
        private readonly float shortOffSeconds;
        private readonly float resetOffSeconds;
        private readonly float turretHeatDamage;
        private readonly float cameraHeatDamage;
        private readonly float generatorOffSeconds;
        private readonly int generatorCredits;
        private readonly int generatorCreditsPerFloor;
        private readonly float generatorShortDamage;
        private readonly float generatorHeatDamage;
        private readonly float generatorResetDamage;
        private readonly int terminalCreditsMin;
        private readonly int terminalCreditsMax;
        private readonly float terminalRadiusPx;
        private readonly float terminalOffSeconds;
        private readonly int atmCredits;
        private readonly int atmCreditsPerFloor;
        private readonly float mainframeShortSeconds;
        private readonly float mainframeHeatSeconds;
        private readonly float doorNoisePx;
        private readonly float vendingNoisePx;

        public HackDevices(FieldReader r)
        {
            turretAllySeconds = r.Float("turretAllySeconds", 1f, 120f, "Übernahme: so lange schießt ein Geschütz für die Brüder");
            turretRestSeconds = r.Float("turretRestSeconds", 0f, 60f, "so lange ist es danach aus");
            shortOffSeconds = r.Float("shortOffSeconds", 0f, 300f, "Kurzschluss: so lange sind Geschütz und Kamera aus");
            resetOffSeconds = r.Float("resetOffSeconds", 0f, 300f, "Systemreset: so lange sind Geschütz und Kamera aus");
            turretHeatDamage = r.Float("turretHeatDamage", 0f, 1000f, "Überhitzung: Schaden am Geschütz");
            cameraHeatDamage = r.Float("cameraHeatDamage", 0f, 1000f, "Überhitzung: Schaden an der Kamera");
            generatorOffSeconds = r.Float("generatorOffSeconds", 0f, 300f, "Übernahme: so lange ist ein Generator dunkel");
            generatorCredits = r.Int("generatorCredits", 0, 1000, "Übernahme: Credits aus dem Generator, einmal");
            generatorCreditsPerFloor = r.Int("generatorCreditsPerFloor", 0, 100, "dazu je Ebene");
            generatorShortDamage = r.Float("generatorShortDamage", 0f, 1000f, "Kurzschluss: Schaden am Generator");
            generatorHeatDamage = r.Float("generatorHeatDamage", 0f, 1000f, "Überhitzung: Schaden am Generator");
            generatorResetDamage = r.Float("generatorResetDamage", 0f, 1000f, "Systemreset: Schaden am Generator");
            terminalCreditsMin = r.Int("terminalCreditsMin", 0, 1000, "wenigste Credits aus einem Terminal");
            terminalCreditsMax = r.Int("terminalCreditsMax", terminalCreditsMin, 1000, "meiste Credits aus einem Terminal");
            terminalRadiusPx = r.Float("terminalRadiusPx", 0f, 5000f, "so weit schaltet ein Terminal Kameras und Geschütze aus");
            terminalOffSeconds = r.Float("terminalOffSeconds", 0f, 300f, "so lange bleiben sie aus");
            atmCredits = r.Int("atmCredits", 0, 1000, "Credits aus einem Geldautomaten");
            atmCreditsPerFloor = r.Int("atmCreditsPerFloor", 0, 100, "dazu je Ebene");
            MainframeRadiusPx = r.Float("mainframeRadiusPx", 0f, 5000f,
                "Kurzschluss und Überhitzung am Mainframe: so weit gehen Kameras und Geschütze aus");
            mainframeShortSeconds = r.Float("mainframeShortSeconds", 0f, 300f, "Kurzschluss: so lange bleiben sie aus");
            mainframeHeatSeconds = r.Float("mainframeHeatSeconds", 0f, 300f, "Überhitzung: so lange bleiben sie aus");
            doorNoisePx = r.Float("doorNoisePx", 0f, 2000f, "Überhitzung einer Tür: Hörweite");
            vendingNoisePx = r.Float("vendingNoisePx", 0f, 2000f, "Überhitzung eines Automaten: Hörweite");
        }

        public float MainframeRadiusPx { get; }

        public void OpenDoor(FloorContext c, Player player, Door door, HackProgram program)
        {
            Devices.Unlock(c, door, player.Id);
            if (program == HackProgram.Overheat)
            {
                NoiseService.Make(c, c.Map.CenterOf(door.TileX, door.TileY), doorNoisePx, player.Id);
            }
        }

        public void Apply(FloorContext c, Player player, Prop prop, HackTargetKind kind, HackProgram program)
        {
            switch (kind)
            {
                case HackTargetKind.Turret:
                    HitTurret(c, player, prop, program);
                    break;
                case HackTargetKind.Camera:
                    HitCamera(c, player, prop, program);
                    break;
                case HackTargetKind.Generator:
                    HitGenerator(c, player, prop, program);
                    break;
                case HackTargetKind.Mainframe when program == HackProgram.Short || program == HackProgram.Overheat:
                    Devices.SwitchOffAround(c, prop.Pos, MainframeRadiusPx,
                        program == HackProgram.Short ? mainframeShortSeconds : mainframeHeatSeconds, player.Id);
                    break;
                case HackTargetKind.Terminal:
                    Devices.DropCredits(c, prop, c.Loot.RangeInt(terminalCreditsMin, terminalCreditsMax + 1));
                    Devices.SwitchOffAround(c, prop.Pos, terminalRadiusPx, terminalOffSeconds, player.Id);
                    Devices.MarkUsed(c, prop, player.Id);
                    break;
                case HackTargetKind.Atm:
                    Devices.DropCredits(c, prop, atmCredits + atmCreditsPerFloor * c.Floor.Number);
                    Devices.MarkUsed(c, prop, player.Id);
                    break;
                case HackTargetKind.Vending:
                    Devices.DropWare(c, prop);
                    Devices.MarkUsed(c, prop, player.Id);
                    break;
                case HackTargetKind.Safe:
                    Devices.OpenSafe(c, prop, player.Id);
                    break;
                default:
                    Devices.MarkUsed(c, prop, player.Id);
                    break;
            }

            if (!HackKinds.IsRisky(kind, program))
            {
                return;
            }

            if (kind == HackTargetKind.Vending)
            {
                NoiseService.Make(c, prop.Pos, vendingNoisePx, player.Id);
            }
            else
            {
                AlarmService.Raise(c, prop.Pos, player.Id, AlarmReasons.Hack);
            }
        }

        private void HitTurret(FloorContext c, Player player, Prop turret, HackProgram program)
        {
            if (program == HackProgram.Takeover)
            {
                Devices.TakeOver(c, turret, turretAllySeconds, turretRestSeconds, player.Id);
            }
            else if (program == HackProgram.Overheat)
            {
                PropDamageService.Damage(c, turret, turretHeatDamage, player.Id, SourceSide.Brother);
            }
            else
            {
                Devices.SwitchOff(c, turret, program == HackProgram.Short ? shortOffSeconds : resetOffSeconds, player.Id);
            }
        }

        private void HitCamera(FloorContext c, Player player, Prop camera, HackProgram program)
        {
            if (program == HackProgram.Overheat)
            {
                PropDamageService.Damage(c, camera, cameraHeatDamage, player.Id, SourceSide.Brother);
                return;
            }

            // Eine übernommene Kamera meldet für den Rest der Ebene niemanden mehr.
            Devices.SwitchOff(c, camera, program == HackProgram.Takeover ? float.PositiveInfinity
                : program == HackProgram.Short ? shortOffSeconds : resetOffSeconds, player.Id);
        }

        private void HitGenerator(FloorContext c, Player player, Prop generator, HackProgram program)
        {
            if (program == HackProgram.Takeover)
            {
                generator.State.UseCount++;
                Devices.SwitchOff(c, generator, generatorOffSeconds, player.Id);
                Devices.DropCredits(c, generator, generatorCredits + generatorCreditsPerFloor * c.Floor.Number);
                return;
            }

            PropDamageService.Damage(c, generator, program == HackProgram.Short ? generatorShortDamage
                : program == HackProgram.Overheat ? generatorHeatDamage : generatorResetDamage, player.Id, SourceSide.Brother);
        }
    }
}
