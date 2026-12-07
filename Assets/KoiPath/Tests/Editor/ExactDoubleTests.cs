using NUnit.Framework;

namespace KoiPath.Tests
{
    public class ExactDoubleTests
    {
        [Test]
        public void ParsesNodeShortestStringsToTheExactDouble()
        {
            Assert.AreEqual(906659 / 1000003.0, ExactDouble.Parse("0.90665628003116"));
            Assert.AreEqual(0.32 + 2 * 0.045, ExactDouble.Parse("0.41000000000000003"));
            Assert.AreEqual(1.5, ExactDouble.Parse("1.5"));
            Assert.AreEqual(-2.75, ExactDouble.Parse("-2.75"));
            Assert.AreEqual(1e-7, ExactDouble.Parse("1e-7"));
        }
    }
}
