namespace NeonFrost.Tools.Preview
{
    /// <summary>Hält ein Bild als Bytes Rot, Grün, Blau, Deckkraft, Zeile für Zeile von oben.</summary>
    internal sealed class PixelImage
    {
        public PixelImage(int width, int height)
        {
            Width = width;
            Height = height;
            Bytes = new byte[width * height * 4];
        }

        public int Width { get; }
        public int Height { get; }
        public byte[] Bytes { get; }
    }
}
