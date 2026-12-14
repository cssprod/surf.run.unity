using System.IO;
using Newtonsoft.Json.Linq;
using SurfRun.Sim;
using Xunit;

namespace SurfRun.Tests
{
    public class CosTableTests
    {
        [Fact]
        public void CosMatchesV8BitForBit()
        {
            var table = JArray.Parse(File.ReadAllText(TestPaths.Fixture("cos-table.json")));
            Assert.True(table.Count >= 2000);
            int bad = 0;
            string first = null;
            foreach (var row in table)
            {
                double x = TestPaths.FromHex((string)row[0]);
                double expected = TestPaths.FromHex((string)row[1]);
                double got = SimMath.Cos(x);
                bool ok = double.IsNaN(expected) ? double.IsNaN(got) : TestPaths.Hex(got) == TestPaths.Hex(expected);
                if (!ok)
                {
                    bad++;
                    if (first == null) first = "cos(" + x.ToString("R") + " = 0x" + row[0] + ") expected 0x" + row[1] + " got 0x" + TestPaths.Hex(got);
                }
            }
            Assert.True(bad == 0, bad + " of " + table.Count + " differ; first: " + first);
        }

        [Fact]
        public void JsRoundFollowsEcmaScript()
        {
            Assert.Equal(0.0, SimMath.JsRound(0.49999999999999994));
            Assert.Equal(1.0, SimMath.JsRound(0.5));
            Assert.Equal(3.0, SimMath.JsRound(2.5));
            Assert.Equal(-2.0, SimMath.JsRound(-2.5));
            Assert.Equal(-3.0, SimMath.JsRound(-2.5000000000000004));
            Assert.True(SimMath.IsNegativeZero(SimMath.JsRound(-0.5)));
            Assert.True(SimMath.IsNegativeZero(SimMath.JsRound(-0.2)));
            Assert.False(SimMath.IsNegativeZero(SimMath.JsRound(0.2)));
            Assert.Equal(4503599627370497.0, SimMath.JsRound(4503599627370497.0));
        }

        [Fact]
        public void JsMinMaxSignedZero()
        {
            Assert.False(SimMath.IsNegativeZero(SimMath.JsMax(0.0, -0.0)));
            Assert.False(SimMath.IsNegativeZero(SimMath.JsMax(-0.0, 0.0)));
            Assert.True(SimMath.IsNegativeZero(SimMath.JsMin(0.0, -0.0)));
            Assert.True(SimMath.IsNegativeZero(SimMath.JsMin(-0.0, 0.0)));
            Assert.True(double.IsNaN(SimMath.JsMax(double.NaN, 1)));
            Assert.True(double.IsNaN(SimMath.JsMin(1, double.NaN)));
            Assert.Equal(2.0, SimMath.JsMax(1, 2));
            Assert.Equal(1.0, SimMath.JsMin(1, 2));
        }

        [Fact]
        public void QuantizeMatchesTheWeb()
        {
            var q = SimInput.Quantize(-0.001, false, 0, 0);
            Assert.False(SimMath.IsNegativeZero(q.Carve));
            Assert.Equal(0.0, q.Carve);
            Assert.Equal(0.25, SimInput.Quantize(0.2549, true, 0.3, 3.7).Carve);
            Assert.Equal(1, SimInput.Quantize(0, false, 0.3, 0).Spin);
            Assert.Equal(-1, SimInput.Quantize(0, false, -7, 0).Spin);
            Assert.Equal(3, SimInput.Quantize(0, false, 0, 3).Grab);
            Assert.Equal(2, SimInput.Quantize(0, false, 0, 2.9).Grab);
            Assert.Equal(0, SimInput.Quantize(0, false, 0, 3.1).Grab);
            Assert.Equal(0, SimInput.Quantize(0, false, 0, 0.5).Grab);
            Assert.Equal(1.0, SimInput.Quantize(5, false, 0, 0).Carve);
            Assert.Equal(-1.0, SimInput.Quantize(-5, false, 0, 0).Carve);
            Assert.Equal(0.01, SimInput.Quantize(0.005, false, 0, 0).Carve); // round half up, as Math.round
            Assert.Equal(0.0, SimInput.Quantize(-0.005, false, 0, 0).Carve);
        }
    }
}
