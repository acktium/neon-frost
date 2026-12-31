using NeonFrost.Core.Model;

namespace NeonFrost.Core.Api
{
    /// <summary>Nennt, wo der Lauf gerade steht.</summary>
    public enum SessionPhase
    {
        /// <summary>Eine Ebene läuft; nur hier bewirkt Step etwas.</summary>
        Floor,

        /// <summary>Lagerfeuer zwischen zwei Ebenen.</summary>
        Rest,

        /// <summary>Aufzugfahrt zwischen zwei Etagen; FinishRide beendet sie.</summary>
        Elevator,

        GameOver,
        Victory
    }

    /// <summary>Nennt die seltenen Entscheidungen außerhalb des Takts.</summary>
    public enum RunCommandKind
    {
        /// <summary>Am Lagerfeuer: Brother nimmt das Implantat Key.</summary>
        ChooseMod,

        /// <summary>Am Lagerfeuer: weiter zur nächsten Ebene.</summary>
        FinishRest,

        /// <summary>Am Lagerfeuer: den einen Klon-Chip des Laufs kaufen.</summary>
        BuyChip,

        /// <summary>Jederzeit: andere Wahl der Brüder (Options).</summary>
        SetOptions,

        /// <summary>Am Lagerfeuer: Brother nimmt seine Wahl zurück und darf neu wählen.</summary>
        UndoMod,

        /// <summary>Aufzugfahrt zu Ende oder übersprungen: Die nächste Etage beginnt.</summary>
        FinishRide
    }

    /// <summary>Trägt eine seltene Entscheidung, die nicht in den Eingabestrom gehört.</summary>
    public readonly struct RunCommand
    {
        public readonly RunCommandKind Kind;
        public readonly BrotherId Brother;
        public readonly string Key;
        public readonly RunOptions Options;

        private RunCommand(RunCommandKind kind, BrotherId brother = BrotherId.Big, string key = "", RunOptions options = null)
        {
            Kind = kind;
            Brother = brother;
            Key = key;
            Options = options;
        }

        public static RunCommand ChooseMod(BrotherId brother, string mod)
        {
            return new RunCommand(RunCommandKind.ChooseMod, brother, mod);
        }

        public static RunCommand FinishRest()
        {
            return new RunCommand(RunCommandKind.FinishRest);
        }

        public static RunCommand FinishRide()
        {
            return new RunCommand(RunCommandKind.FinishRide);
        }

        public static RunCommand BuyChip()
        {
            return new RunCommand(RunCommandKind.BuyChip);
        }

        public static RunCommand SetOptions(RunOptions options)
        {
            return new RunCommand(RunCommandKind.SetOptions, options: options);
        }

        public static RunCommand UndoMod(BrotherId brother)
        {
            return new RunCommand(RunCommandKind.UndoMod, brother);
        }
    }

    /// <summary>Sagt, ob eine Entscheidung galt; wenn nicht, hat sich nichts geändert.</summary>
    public readonly struct CommandResult
    {
        public readonly bool IsDone;

        /// <summary>Grund der Ablehnung als Textschlüssel; leer, wenn sie galt.</summary>
        public readonly string Reason;

        private CommandResult(bool isDone, string reason)
        {
            IsDone = isDone;
            Reason = reason;
        }

        public static CommandResult Done => new CommandResult(true, "");

        public static CommandResult Refused(string reason)
        {
            return new CommandResult(false, reason);
        }
    }
}
