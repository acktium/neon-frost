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

        /// <summary>Der letzte Boss ist besiegt: Auf der Spitze stimmen die Brüder ab (Decide), danach folgt Victory.</summary>
        Summit,

        GameOver,

        /// <summary>Gewonnen; RunState.Ending nennt das Ende.</summary>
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
        FinishRide,

        /// <summary>Am Lagerfeuer und auf der Spitze: beide haben abgestimmt, Kai für Answer, Milo für OtherAnswer.</summary>
        Decide
    }

    /// <summary>Trägt eine seltene Entscheidung, die nicht in den Eingabestrom gehört.</summary>
    public readonly struct RunCommand
    {
        public readonly RunCommandKind Kind;
        public readonly BrotherId Brother;
        public readonly string Key;
        public readonly RunOptions Options;

        /// <summary>Stimme zur gemeinsamen Frage: 0 oder 1.</summary>
        public readonly int Answer;

        public readonly int OtherAnswer;

        private RunCommand(RunCommandKind kind, BrotherId brother = BrotherId.Big, string key = "", RunOptions options = null,
            int answer = 0, int otherAnswer = 0)
        {
            Answer = answer;
            OtherAnswer = otherAnswer;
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

        /// <summary>Wer allein entscheidet, gibt seine Stimme zweimal ab.</summary>
        public static RunCommand Decide(int bigVote, int smallVote)
        {
            return new RunCommand(RunCommandKind.Decide, answer: bigVote, otherAnswer: smallVote);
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
