using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NeonFrost.Core.Tests.Content;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft, dass die Breiten in FontWidths zur mitgelieferten Schrift passen und die Schrift alle Zeichen kennt.</summary>
    public sealed class FontTests
    {
        [Test]
        public void TheTableMatchesTheFontFile()
        {
            var font = new FontFile(FontPath("ui.ttf"));
            for (char c = ' '; c < 256; c++)
            {
                if (c > '~' && c < 160)
                {
                    continue;
                }

                Assert.That(FontWidths.Of(c), Is.EqualTo(font.WidthOf(c)).Within(1), "Zeichen " + (int)c);
            }
        }

        [Test]
        public void EveryCharacterOfTheTextsIsInTheFontAndNeverWiderThanAssumed()
        {
            var font = new FontFile(FontPath("ui.ttf"));
            var used = new HashSet<char>();
            foreach (string file in Directory.GetFiles(ContentPath(), "*.json", SearchOption.AllDirectories))
            {
                used.UnionWith(File.ReadAllText(file));
            }

            Assert.That(used, Is.SupersetOf("ÄÖÜäöüß"));
            foreach (char c in used.Where(c => c >= ' '))
            {
                Assert.That(font.Has(c), Is.True, "In der Schrift fehlt " + c + " (" + (int)c + ").");
                Assert.That(font.WidthOf(c), Is.LessThanOrEqualTo(FontWidths.Of(c) + 1), c.ToString());
            }
        }

        [Test]
        public void TheLicenceLiesNextToTheFont()
        {
            Assert.That(File.ReadAllText(FontPath("OFL-barlow.txt")), Does.Contain("SIL OPEN FONT LICENSE"));
        }

        [Test]
        public void BoldIsWiderAndUnitsStayWithTheirNumber()
        {
            Assert.That(TextFit.Width("Aufzug", 20f, isBold: true), Is.GreaterThan(TextFit.Width("Aufzug", 20f)));
            float width = TextFit.Width("höchstens alle 2", 13f) + 1f;
            Assert.That(TextFit.Wrap("höchstens alle 2 s", width, 13f), Is.EqualTo(new[] { "höchstens alle", "2 s" }));
        }

        private static string ContentPath()
        {
            return RealContent.ContentFolder;
        }

        private static string FontPath(string file)
        {
            return Path.Combine(ContentPath(), "..", "Assets", "NeonFrost", "Resources", "Fonts", file);
        }

        // Liest aus einer TrueType-Datei nur, welche Zeichen es gibt (cmap, Format 4) und wie breit sie sind (hmtx).
        private sealed class FontFile
        {
            private readonly byte[] _bytes;
            private readonly int _segments;
            private readonly int _segmentCount;
            private readonly int _metrics;
            private readonly int _metricCount;
            private readonly int _unitsPerEm;

            public FontFile(string path)
            {
                _bytes = File.ReadAllBytes(path);
                _unitsPerEm = U16(Table("head") + 18);
                _metricCount = U16(Table("hhea") + 34);
                _metrics = Table("hmtx");
                int cmap = Table("cmap");
                for (int i = 0; i < U16(cmap + 2); i++)
                {
                    int sub = cmap + I32(cmap + 4 + i * 8 + 4);
                    if (U16(sub) == 4)
                    {
                        _segments = sub + 14;
                        _segmentCount = U16(sub + 6) / 2;
                    }
                }

                Assert.That(_segmentCount, Is.GreaterThan(0), "keine lesbare Zeichentabelle");
            }

            public bool Has(char c)
            {
                return GlyphOf(c) != 0;
            }

            public int WidthOf(char c)
            {
                int glyph = Math.Min(GlyphOf(c), _metricCount - 1);
                return (int)MathF.Round(U16(_metrics + glyph * 4) * 1000f / _unitsPerEm);
            }

            private int GlyphOf(char c)
            {
                int starts = _segments + _segmentCount * 2 + 2;
                for (int i = 0; i < _segmentCount; i++)
                {
                    if (c > U16(_segments + i * 2))
                    {
                        continue;
                    }

                    int start = U16(starts + i * 2);
                    if (c < start)
                    {
                        return 0;
                    }

                    int delta = U16(starts + _segmentCount * 2 + i * 2);
                    int place = starts + _segmentCount * 4 + i * 2;
                    int offset = U16(place);
                    int glyph = offset == 0 ? c : U16(place + offset + (c - start) * 2);
                    return offset != 0 && glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
                }

                return 0;
            }

            private int Table(string name)
            {
                for (int i = 0; i < U16(4); i++)
                {
                    int entry = 12 + i * 16;
                    if (Encoding.ASCII.GetString(_bytes, entry, 4) == name)
                    {
                        return I32(entry + 8);
                    }
                }

                throw new InvalidDataException(name);
            }

            private int U16(int at)
            {
                return (_bytes[at] << 8) | _bytes[at + 1];
            }

            private int I32(int at)
            {
                return (U16(at) << 16) | U16(at + 2);
            }
        }
    }
}
