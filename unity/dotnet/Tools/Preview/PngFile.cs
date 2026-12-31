using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace NeonFrost.Tools.Preview
{
    /// <summary>
    /// Liest und schreibt PNG-Dateien, so weit die Vorschau es braucht: 8 Bit je Kanal, RGBA, ohne Zeilensprung. Genau so
    /// legt der Bilderexport alle Bilder ab; alles andere ist ein lauter Fehler.
    /// </summary>
    internal static class PngFile
    {
        private const int SignatureLength = 8;
        private const int ChunkOverhead = 12;
        private const int Channels = 4;
        private const byte ColorTypeRgba = 6;

        public static PixelImage Read(byte[] data, string name)
        {
            PixelImage image = null;
            var packed = new MemoryStream();
            for (int at = SignatureLength; at + ChunkOverhead <= data.Length;)
            {
                int length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(at));
                string type = Encoding.ASCII.GetString(data, at + 4, 4);
                int body = at + 8;
                if (type == "IHDR")
                {
                    if (data[body + 8] != 8 || data[body + 9] != ColorTypeRgba || data[body + 12] != 0)
                    {
                        throw new InvalidDataException(name + " ist kein PNG mit 8 Bit RGBA ohne Zeilensprung.");
                    }

                    image = new PixelImage(BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(body)),
                        BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(body + 4)));
                }
                else if (type == "IDAT")
                {
                    packed.Write(data, body, length);
                }

                at += length + ChunkOverhead;
            }

            if (image == null)
            {
                throw new InvalidDataException(name + " hat keinen PNG-Kopf.");
            }

            packed.Position = 0;
            using var unpacked = new ZLibStream(packed, CompressionMode.Decompress);
            Unfilter(unpacked, image);
            return image;
        }

        public static void Write(string path, PixelImage image)
        {
            using FileStream file = File.Create(path);
            file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var header = new byte[13];
            BinaryPrimitives.WriteInt32BigEndian(header, image.Width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), image.Height);
            header[8] = 8;
            header[9] = ColorTypeRgba;
            WriteChunk(file, "IHDR", header);
            var packed = new MemoryStream();
            using (var stream = new ZLibStream(packed, CompressionLevel.Fastest, true))
            {
                int stride = image.Width * Channels;
                for (int y = 0; y < image.Height; y++)
                {
                    stream.WriteByte(0);
                    stream.Write(image.Bytes, y * stride, stride);
                }
            }

            WriteChunk(file, "IDAT", packed.ToArray());
            WriteChunk(file, "IEND", Array.Empty<byte>());
        }

        private static void WriteChunk(Stream file, string type, byte[] body)
        {
            var number = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, body.Length);
            file.Write(number);
            byte[] name = Encoding.ASCII.GetBytes(type);
            file.Write(name);
            file.Write(body);
            BinaryPrimitives.WriteUInt32BigEndian(number, Crc(body, Crc(name, uint.MaxValue)) ^ uint.MaxValue);
            file.Write(number);
        }

        // Prüfsumme nach der PNG-Beschreibung, Bit für Bit gerechnet.
        private static uint Crc(byte[] bytes, uint crc)
        {
            foreach (byte value in bytes)
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++)
                {
                    crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
                }
            }

            return crc;
        }

        // Nimmt den Vorhersagefilter jeder Zeile zurück.
        private static void Unfilter(Stream source, PixelImage image)
        {
            int stride = image.Width * Channels;
            byte[] pixels = image.Bytes;
            for (int y = 0; y < image.Height; y++)
            {
                int filter = source.ReadByte();
                int start = y * stride;
                for (int read = 0; read < stride;)
                {
                    int got = source.Read(pixels, start + read, stride - read);
                    if (got <= 0)
                    {
                        throw new InvalidDataException("Die Bilddaten enden zu früh.");
                    }

                    read += got;
                }

                for (int x = 0; x < stride; x++)
                {
                    int left = x >= Channels ? pixels[start + x - Channels] : 0;
                    int up = y > 0 ? pixels[start + x - stride] : 0;
                    int corner = x >= Channels && y > 0 ? pixels[start + x - stride - Channels] : 0;
                    pixels[start + x] = (byte)(pixels[start + x] + Predict(filter, left, up, corner));
                }
            }
        }

        private static int Predict(int filter, int left, int up, int corner)
        {
            switch (filter)
            {
                case 1:
                    return left;
                case 2:
                    return up;
                case 3:
                    return (left + up) / 2;
                case 4:
                    int guess = left + up - corner;
                    int toLeft = Math.Abs(guess - left);
                    int toUp = Math.Abs(guess - up);
                    int toCorner = Math.Abs(guess - corner);
                    return toLeft <= toUp && toLeft <= toCorner ? left : toUp <= toCorner ? up : corner;
                default:
                    return 0;
            }
        }
    }
}
