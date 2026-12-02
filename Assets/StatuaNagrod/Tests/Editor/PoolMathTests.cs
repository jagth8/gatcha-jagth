using System;
using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    public class PoolMathTests
    {
        [Test]
        public void Percentages_OfExamplePool_Are70_25_5()
        {
            double[] percent = PoolMath.Percentages(new[] { 70, 25, 5 });

            Assert.AreEqual(70.0, percent[0], 1e-9);
            Assert.AreEqual(25.0, percent[1], 1e-9);
            Assert.AreEqual(5.0, percent[2], 1e-9);
        }

        [Test]
        public void Percentages_Weights7_2_1_EqualWeights70_20_10()
        {
            double[] small = PoolMath.Percentages(new[] { 7, 2, 1 });
            double[] large = PoolMath.Percentages(new[] { 70, 20, 10 });

            Assert.AreEqual(70.0, small[0], 1e-9);
            Assert.AreEqual(20.0, small[1], 1e-9);
            Assert.AreEqual(10.0, small[2], 1e-9);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(large[i], small[i], 1e-9);
        }

        [Test]
        public void Percentages_WithZeroTotal_AreAllZero()
        {
            double[] percent = PoolMath.Percentages(new[] { 0, 0 });

            Assert.AreEqual(0.0, percent[0]);
            Assert.AreEqual(0.0, percent[1]);
        }

        [Test]
        public void Percentages_TreatNegativeWeightAsZero()
        {
            double[] percent = PoolMath.Percentages(new[] { -5, 10 });

            Assert.AreEqual(0.0, percent[0]);
            Assert.AreEqual(100.0, percent[1], 1e-9);
        }

        [Test]
        public void Reduce_DividesByGreatestCommonDivisor()
        {
            CollectionAssert.AreEqual(new[] { 7, 2, 1 }, PoolMath.Reduce(new[] { 70, 20, 10 }));
            CollectionAssert.AreEqual(new[] { 0, 2, 3 }, PoolMath.Reduce(new[] { 0, 6, 9 }));
            CollectionAssert.AreEqual(new[] { 14, 5, 1 }, PoolMath.Reduce(new[] { 70, 25, 5 }));
            CollectionAssert.AreEqual(new[] { 0, 1 }, PoolMath.Reduce(new[] { -3, 8 }));
        }

        [Test]
        public void PickIndex_MapsRollsToEntries_WithBoundaries()
        {
            var weights = new[] { 7, 2, 1 };

            Assert.AreEqual(0, PoolMath.PickIndex(weights, 0));
            Assert.AreEqual(0, PoolMath.PickIndex(weights, 6));
            Assert.AreEqual(1, PoolMath.PickIndex(weights, 7));
            Assert.AreEqual(1, PoolMath.PickIndex(weights, 8));
            Assert.AreEqual(2, PoolMath.PickIndex(weights, 9));
            Assert.AreEqual(-1, PoolMath.PickIndex(weights, 10));
            Assert.AreEqual(-1, PoolMath.PickIndex(weights, -1));
        }

        [Test]
        public void PickIndex_SkipsEntriesWithZeroWeight()
        {
            var weights = new[] { 0, 5, 0 };

            Assert.AreEqual(1, PoolMath.PickIndex(weights, 0));
            Assert.AreEqual(1, PoolMath.PickIndex(weights, 4));
        }

        [Test]
        public void Pick_WithZeroTotal_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, PoolMath.Pick(new[] { 0, 0 }, new SplitMix64Random(1)));
        }

        [Test]
        public void Pick_FollowsWeights_Over100000Draws()
        {
            var rng = new SplitMix64Random(12345);
            var weights = new[] { 70, 25, 5 };
            var counts = new int[3];

            for (int i = 0; i < 100000; i++)
                counts[PoolMath.Pick(weights, rng)]++;

            Assert.AreEqual(70000, counts[0], 1000);
            Assert.AreEqual(25000, counts[1], 1000);
            Assert.AreEqual(5000, counts[2], 500);
        }

        [Test]
        public void Pick_ScaledWeights_GiveIdenticalSequenceForSameSeed()
        {
            var small = new SplitMix64Random(2024);
            var large = new SplitMix64Random(2024);

            for (int i = 0; i < 1000; i++)
                Assert.AreEqual(PoolMath.Pick(new[] { 7, 2, 1 }, small), PoolMath.Pick(new[] { 70, 20, 10 }, large));
        }

        [Test]
        public void Random_SameSeed_GivesSameSequence()
        {
            var a = new SplitMix64Random(7);
            var b = new SplitMix64Random(7);

            for (int i = 0; i < 100; i++)
                Assert.AreEqual(a.NextBelow(1000), b.NextBelow(1000));
        }

        [Test]
        public void Random_DifferentSeeds_GiveDifferentSequences()
        {
            var a = new SplitMix64Random(1);
            var b = new SplitMix64Random(2);
            bool anyDifferent = false;

            for (int i = 0; i < 20; i++)
            {
                if (a.NextBelow(1000000) != b.NextBelow(1000000))
                    anyDifferent = true;
            }
            Assert.IsTrue(anyDifferent);
        }

        [Test]
        public void Random_NextBelow_StaysInRange()
        {
            var rng = new SplitMix64Random(99);
            long[] bounds = { 1, 2, 3, 10, 1L << 40 };

            foreach (long bound in bounds)
            {
                for (int i = 0; i < 1000; i++)
                {
                    long value = rng.NextBelow(bound);
                    Assert.GreaterOrEqual(value, 0, "bound " + bound);
                    Assert.Less(value, bound, "bound " + bound);
                }
            }
        }

        [Test]
        public void Random_NextBelow_ZeroOrNegative_Throws()
        {
            var rng = new SplitMix64Random(1);

            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextBelow(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextBelow(-5));
        }
    }
}
