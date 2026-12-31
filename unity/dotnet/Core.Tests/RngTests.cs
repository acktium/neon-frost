using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Math;
using NUnit.Framework;

namespace NeonFrost.Core.Tests
{
    /// <summary>Prüft, dass der Zufall reproduzierbar, gleichmäßig und in getrennten Strömen läuft.</summary>
    public sealed class RngTests
    {
        [Test]
        public void MatchesThePublishedPcg32Reference()
        {
            // Referenzwerte des PCG-Autors (pcg32-demo, Seed 42, Strom 54).
            var rng = new Rng(42UL, 54UL);
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            Assert.That(expected.Select(_ => rng.NextUInt()).ToArray(), Is.EqualTo(expected));
        }

        [Test]
        public void SameSeedGivesSameSequence()
        {
            var a = new Rng(7UL, 3UL);
            var b = new Rng(7UL, 3UL);
            for (int i = 0; i < 1000; i++)
            {
                Assert.AreEqual(a.NextUInt(), b.NextUInt());
            }
        }

        [Test]
        public void ForkDoesNotDependOnEarlierRolls()
        {
            var fresh = new Rng(99UL);
            var used = new Rng(99UL);
            for (int i = 0; i < 50; i++)
            {
                used.NextUInt();
            }

            Assert.AreEqual(fresh.Fork(2UL).NextUInt(), used.Fork(2UL).NextUInt());
        }

        [Test]
        public void ForksWithDifferentNumbersDiffer()
        {
            var rng = new Rng(1UL);
            uint[] firsts = Enumerable.Range(0, 200).Select(i => rng.Fork((ulong)i).NextUInt()).ToArray();
            Assert.That(firsts.Distinct().Count(), Is.EqualTo(firsts.Length));
        }

        [Test]
        public void NextFloatStaysBelowOneAndIsEven()
        {
            var rng = new Rng(5UL);
            double sum = 0d;
            for (int i = 0; i < 100000; i++)
            {
                float value = rng.NextFloat();
                Assert.That(value, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
                sum += value;
            }

            Assert.That(sum / 100000d, Is.EqualTo(0.5d).Within(0.01d));
        }

        [Test]
        public void RangeIntCoversBothEndsAndExcludesMax()
        {
            var rng = new Rng(5UL);
            var counts = new int[5];
            for (int i = 0; i < 50000; i++)
            {
                counts[rng.RangeInt(-2, 3) + 2]++;
            }

            Assert.That(counts, Is.All.InRange(9500, 10500));
        }

        [Test]
        public void RangeIntRejectsEmptyRange()
        {
            Assert.That(() => new Rng(1UL).RangeInt(3, 3), Throws.ArgumentException);
            Assert.That(() => new Rng(1UL).Pick(Array.Empty<int>()), Throws.ArgumentException);
        }

        [Test]
        public void ChanceZeroNeverAndOneAlways()
        {
            var rng = new Rng(11UL);
            for (int i = 0; i < 1000; i++)
            {
                Assert.That(rng.Chance(0f), Is.False);
                Assert.That(rng.Chance(1f), Is.True);
            }
        }

        [Test]
        public void ShuffleKeepsEveryItemAndIsReproducible()
        {
            List<int> a = Enumerable.Range(0, 20).ToList();
            List<int> b = Enumerable.Range(0, 20).ToList();
            new Rng(8UL).Shuffle(a);
            new Rng(8UL).Shuffle(b);
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a, Is.Not.EqualTo(Enumerable.Range(0, 20)));
            Assert.That(a, Is.EquivalentTo(Enumerable.Range(0, 20)));
        }
    }
}
