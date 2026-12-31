using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>Verkürzt die Haltezeiten an Technik auf feste Werte; schneller ist schneller, nie langsamer.</summary>
    internal sealed class FastHacking : Passive
    {
        private readonly float doorSeconds;
        private readonly float machineSeconds;
        private readonly float mainframeSeconds;

        public FastHacking(FieldReader r)
        {
            doorSeconds = r.Float("doorSeconds", 0f, 10f, "Haltezeit an verriegelten Türen");
            machineSeconds = r.Float("machineSeconds", 0f, 10f, "Haltezeit an Safe, Terminal und Geldautomat");
            mainframeSeconds = r.Float("mainframeSeconds", 0f, 10f, "Haltezeit am Mainframe");
        }

        public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
        {
            float seconds;
            switch (sheet.Stat)
            {
                case Stat.DoorHackSeconds:
                    seconds = doorSeconds;
                    break;
                case Stat.MachineHackSeconds:
                    seconds = machineSeconds;
                    break;
                case Stat.MainframeHackSeconds:
                    seconds = mainframeSeconds;
                    break;
                default:
                    return;
            }

            if (seconds < sheet.Value)
            {
                sheet.Multiply(StatSourceKind.Permanent, slot.SourceName, seconds / sheet.Value);
            }
        }
    }
}
