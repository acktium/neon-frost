using NeonFrost.Tools.Authoring;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Legt neue Inhalte aus Vorlagen und neue Bausteine nach dem Muster ihrer Familie an.</summary>
    internal sealed class NewCommand : ICommand
    {
        private const string Block = "block";
        private const string Level = "level";

        public string Name => "new";
        public string Summary => "legt etwas Neues an: new weapon <kennung>, new block <familie> <Name>";

        public int Run(string[] args, ToolContext context)
        {
            if (args.Length == 3 && args[0] == Block)
            {
                return BlockCreator.Run(args[1], args[2], context);
            }

            if ((args.Length == 2 || args.Length == 3) && args[0] == Level)
            {
                return LevelCreator.Run(args[1], args.Length == 3 ? args[2] : "", context);
            }

            ContentKind kind = args.Length > 0 ? ContentKindList.Find(args[0]) : null;
            if (kind != null && kind.Templates.Count > 0 && (args.Length == 2 || args.Length == 3))
            {
                return ContentCreator.Run(kind, args[1], args.Length == 3 ? args[2] : "", context);
            }

            context.Out.WriteLine(kind != null && kind.Templates.Count == 0
                ? kind.German + " lässt sich nicht aus einer Vorlage anlegen. Lies rezepte/" + kind.Recipe + ".md."
                : "So geht es:");
            context.Out.WriteLine("  new <art> <kennung>          zum Beispiel: new weapon ice_rifle");
            context.Out.WriteLine("  new <art> <kennung> <vorlage> zum Beispiel: new enemy sniper shooter");
            context.Out.WriteLine("  new level <kennung> <karte>  zum Beispiel: new level e02_v06 e02_v01; ohne Karte: kleine Vorlage");
            context.Out.WriteLine("  new block <familie> <Name>   zum Beispiel: new block hit_effect Poison");
            context.Out.WriteLine("Arten: " + ContentKindList.Names(true) + ", " + Level);
            context.Out.WriteLine("Familien: " + BlockCreator.FamilyNames());
            return 2;
        }
    }
}
