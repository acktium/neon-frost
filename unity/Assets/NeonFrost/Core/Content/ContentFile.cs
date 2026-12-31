namespace NeonFrost.Core.Content
{
    /// <summary>Öffnet eine Inhaltsdatei und macht aus jedem Lesefehler ein Problem statt einer Ausnahme.</summary>
    public static class ContentFile
    {
        /// <summary>
        /// Liest path und gibt einen FieldReader für sein Wurzelobjekt zurück; null, wenn die Datei unlesbar ist
        /// oder nicht aus einem Objekt besteht (der Grund steht dann in context.Problems).
        /// </summary>
        public static FieldReader Open(IContentSource source, string path, string contentKind, ContentReadContext context)
        {
            string text;
            try
            {
                text = source.ReadText(path);
            }
            catch (ContentReadException error)
            {
                context.Problems.Add(ProblemFactory.UnreadableFile(path, error.Message));
                return null;
            }

            JsonValue root = JsonReader.Read(path, text, context.Problems);
            if (root == null)
            {
                return null;
            }

            if (root.Kind != JsonKind.Object)
            {
                context.Problems.Add(ProblemFactory.WrongType(path, root.Line, "", root.Describe(), "ein Objekt { ... }", "ganze Datei"));
                return null;
            }

            return new FieldReader(root, path, contentKind, context);
        }
    }
}
