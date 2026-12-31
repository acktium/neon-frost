namespace NeonFrost.Tools.Check
{
    /// <summary>Eine Stufe des Prüfbefehls.</summary>
    internal interface IStage
    {
        string Title { get; }

        void Run(ToolContext context, CheckReport report);
    }
}
