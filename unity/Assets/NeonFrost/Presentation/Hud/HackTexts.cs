using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Nennt die Texte der vier Hacks: Name, Kurzwirkung und was der gewählte am markierten Ziel täte.</summary>
    public sealed class HackTexts
    {
        public const int ProgramCount = (int)HackProgram.Reset + 1;

        private const int KindCount = (int)HackTargetKind.Mainframe + 1;

        private readonly string[] _names = new string[ProgramCount];
        private readonly string[] _hints = new string[ProgramCount];
        private readonly string[,] _effects = new string[ProgramCount, KindCount];

        public HackTexts(UiTexts texts)
        {
            for (int i = 0; i < ProgramCount; i++)
            {
                string program = "hud.hack_" + ((HackProgram)i).ToString().ToLowerInvariant();
                _names[i] = texts.Get(program);
                _hints[i] = texts.Get(program + "_hint");
                for (int k = (int)HackTargetKind.None + 1; k < KindCount; k++)
                {
                    string kind = WordOf((HackTargetKind)k, (HackProgram)i);
                    string special = program + "_" + kind;
                    _effects[i, k] = texts.Get(texts.Contains(special) ? special : "hud.hack_" + kind);
                }
            }
        }

        public string NameOf(HackProgram program)
        {
            return _names[(int)program];
        }

        /// <summary>Kurzwirkung, damit man beim Durchschalten weiß, was man gewählt hat.</summary>
        public string HintOf(HackProgram program)
        {
            return _hints[(int)program];
        }

        /// <summary>Wirkung an dieser Zielart; leer ohne Ziel.</summary>
        public string EffectOf(HackProgram program, HackTargetKind kind)
        {
            return _effects[(int)program, (int)kind] ?? "";
        }

        // Nur die Übernahme behandelt Roboter anders als Menschen; Panzerung ändert nur die Kosten.
        private static string WordOf(HackTargetKind kind, HackProgram program)
        {
            bool isPerson = kind == HackTargetKind.Armored || kind == HackTargetKind.Psycho
                || kind == HackTargetKind.Robot && program != HackProgram.Takeover;
            return (isPerson ? HackTargetKind.Person : kind).ToString().ToLowerInvariant();
        }
    }
}
