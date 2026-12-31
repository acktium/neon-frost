using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Abilities
{
    /// <summary>Rechnet aus, was ein Hack an Speicher kostet: Grundpreis je Zielart, Aufschlag für die starken Wirkungen.</summary>
    internal sealed class HackCosts
    {
        private readonly float person;
        private readonly float armored;
        private readonly float psycho;
        private readonly float boss;
        private readonly float robot;
        private readonly float turret;
        private readonly float camera;
        private readonly float door;
        private readonly float safe;
        private readonly float terminal;
        private readonly float atm;
        private readonly float vending;
        private readonly float generator;
        private readonly float mainframe;
        private readonly float surcharge;
        private readonly float max;

        public HackCosts(FieldReader r)
        {
            person = Read(r, "person", "ungepanzerte Menschen");
            armored = Read(r, "armored", "gepanzerte Menschen");
            psycho = Read(r, "psycho", "Cyberpsychos");
            boss = Read(r, "boss", "Bosse");
            robot = Read(r, "robot", "Roboter");
            turret = Read(r, "turret", "Geschütze");
            camera = Read(r, "camera", "Kameras");
            door = Read(r, "door", "verriegelte Türen");
            safe = Read(r, "safe", "Safes");
            terminal = Read(r, "terminal", "Terminals");
            atm = Read(r, "atm", "Geldautomaten");
            vending = Read(r, "vending", "Automaten");
            generator = Read(r, "generator", "Generatoren");
            mainframe = Read(r, "mainframe", "den Mainframe");
            surcharge = r.Float("surcharge", 0f, 20f,
                "Aufschlag: Übernahme und Systemreset an Figuren, Übernahme an Geschütz und Mainframe, Systemreset an Generator "
                + "und Mainframe");
            max = r.Float("max", 1f, 50f, "mehr kostet kein Hack");
        }

        public float Of(HackTargetKind kind, HackProgram program)
        {
            float cost = BaseOf(kind) + (HasSurcharge(kind, program) ? surcharge : 0f);
            return MathUtil.Clamp(cost, 0f, max);
        }

        private static float Read(FieldReader r, string name, string target)
        {
            return r.Float(name, 0f, 50f, "Speicherkosten für " + target);
        }

        private static bool HasSurcharge(HackTargetKind kind, HackProgram program)
        {
            bool isTakeover = program == HackProgram.Takeover;
            bool isReset = program == HackProgram.Reset;
            switch (kind)
            {
                case HackTargetKind.Turret:
                    return isTakeover;
                case HackTargetKind.Generator:
                    return isReset;
                case HackTargetKind.Mainframe:
                    return isTakeover || isReset;
                default:
                    return HackKinds.IsFigure(kind) && (isTakeover || isReset);
            }
        }

        private float BaseOf(HackTargetKind kind)
        {
            switch (kind)
            {
                case HackTargetKind.Person: return person;
                case HackTargetKind.Armored: return armored;
                case HackTargetKind.Psycho: return psycho;
                case HackTargetKind.Boss: return boss;
                case HackTargetKind.Robot: return robot;
                case HackTargetKind.Turret: return turret;
                case HackTargetKind.Camera: return camera;
                case HackTargetKind.Door: return door;
                case HackTargetKind.Safe: return safe;
                case HackTargetKind.Terminal: return terminal;
                case HackTargetKind.Atm: return atm;
                case HackTargetKind.Vending: return vending;
                case HackTargetKind.Generator: return generator;
                case HackTargetKind.Mainframe: return mainframe;
                default: return 0f;
            }
        }
    }
}
