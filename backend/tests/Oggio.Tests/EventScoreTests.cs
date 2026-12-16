// Acceptance Test
// Traces to: L2-123
// Description: Only five complete ratings determine a public event score after five distinct sources.
using Oggio.Domain;

namespace Oggio.Tests;

public class EventScoreTests
{
    [Theory]
    [InlineData(94, 96, 88, 90, 70, 91)]
    [InlineData(50, 55, 60, 40, 70, 53)]
    [InlineData(100, 0, 0, 0, 0, 35)]
    [InlineData(0, 100, 0, 0, 0, 25)]
    [InlineData(0, 0, 100, 0, 0, 15)]
    [InlineData(0, 0, 0, 100, 0, 15)]
    [InlineData(0, 0, 0, 0, 100, 10)]
    [InlineData(0, 0, 0, 0, 5, 1)]
    [InlineData(0, 0, 0, 0, 4, 0)]
    [InlineData(100, 100, 100, 100, 100, 100)]
    public void FixedWeightsRoundOnceWithHalvesUp(int families, int children, int value, int runs, int access, int expected)
    {
        int[] ratings = [families, children, value, runs, access];
        Assert.Null(EventScore.Compute(4, ratings));
        for (var i = 5; i < 105; i++)
            Assert.Equal(expected, EventScore.Compute(i, ratings));
    }

    [Fact]
    public void RejectsMissingExtraAndInvalidFactors()
    {
        Assert.Throws<ArgumentException>(() => EventScore.Compute(5, [98, 77, 0, 90]));
        Assert.Throws<ArgumentException>(() => EventScore.Compute(5, [98, 77, 0, 90, 80, 10]));
        foreach (var bad in new[] { -1, 101, int.MaxValue })
            for (var i = 0; i < 5; i++)
            {
                int[] ratings = [94, 96, 88, 90, 70];
                ratings[i] = bad;
                Assert.Throws<ArgumentException>(() => EventScore.Compute(5, ratings));
            }
    }
}
