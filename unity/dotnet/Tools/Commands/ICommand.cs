namespace NeonFrost.Tools.Commands
{
    /// <summary>Ein Befehl der Werkzeuge; jeder steht in einer eigenen Datei und in CommandList.</summary>
    internal interface ICommand
    {
        string Name { get; }

        /// <summary>Ein deutscher Satz für die Hilfe.</summary>
        string Summary { get; }

        /// <summary>Führt den Befehl aus; args enthält nur, was nach dem Namen steht. Ergebnis ist der Exit-Code.</summary>
        int Run(string[] args, ToolContext context);
    }
}
