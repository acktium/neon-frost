namespace NeonFrost.Tools.Check
{
    /// <summary>
    /// Steht für eine Stufe, die ARCHITEKTUR.md vorsieht, die aber noch niemand gebaut hat. Sie prüft nichts und sagt genau das;
    /// ist die echte Stufe da, ersetzt sie diese Zeile in StageList.
    /// </summary>
    internal sealed class MissingStage : IStage
    {
        private readonly string purpose;

        public MissingStage(string title, string purpose)
        {
            Title = title;
            this.purpose = purpose;
        }

        public string Title { get; }

        public void Run(ToolContext context, CheckReport report)
        {
            report.Skip("Diese Stufe gibt es noch nicht. Ungeprüft bleibt: " + purpose);
        }
    }
}
