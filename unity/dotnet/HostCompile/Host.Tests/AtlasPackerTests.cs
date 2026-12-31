using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace NeonFrost.Host.Tests
{
    /// <summary>Atlas: Kein Bild ragt hinaus, keines überdeckt ein anderes.</summary>
    public sealed class AtlasPackerTests
    {
        private const int Size = 256;

        [Test]
        public void RectanglesNeverOverlapOrLeaveThePage()
        {
            var packer = new AtlasPacker(Size);
            var random = new Random(5);
            var taken = new HashSet<(int, int, int)>();
            int lastPage = 0;
            for (int i = 0; i < 200; i++)
            {
                int width = random.Next(1, 60);
                int height = random.Next(1, 60);
                (int page, int left, int bottom) = packer.Place(width, height);
                lastPage = page;
                Assert.That(left + width, Is.LessThanOrEqualTo(Size));
                Assert.That(bottom + height, Is.LessThanOrEqualTo(Size));
                bool isFree = true;
                for (int cell = 0; cell < width * height; cell++)
                {
                    isFree &= taken.Add((page, left + cell % width, bottom + cell / width));
                }

                Assert.That(isFree, Is.True, "Überdeckung bei Bild " + i);
            }

            Assert.That(lastPage, Is.GreaterThan(0), "Der Test soll auch den Seitenwechsel treffen.");
        }

        [Test]
        public void ExactFitWorksAndTooLargeFails()
        {
            Assert.That(new AtlasPacker(Size).Place(Size, Size), Is.EqualTo((0, 0, 0)));
            Assert.Throws<ArgumentException>(() => new AtlasPacker(Size).Place(Size + 1, 1));
        }
    }
}
