namespace PerformancePatterns.Tests.Txt;

using System.Globalization;

using PerformancePatterns.Txt;

using Xunit;

public sealed class DoubleFormatterTest
{
    private const string TwoDecimalsFormat = "0.##";

    [Theory]
    [InlineData(0d)]
    [InlineData(1d)]
    [InlineData(-1d)]
    [InlineData(1.5)]
    [InlineData(-1.25)]
    [InlineData(0.01)]
    [InlineData(-0.01)]
    [InlineData(0.005)]
    [InlineData(-0.005)]
    [InlineData(-0.001)]
    [InlineData(1.005)]
    [InlineData(9999999.995)]
    [InlineData(81815292.75499997)]
    [InlineData(9999999999999.99)]
    [InlineData(1e13)]
    [InlineData(95480060221385.19)]
    [InlineData(1e15)]
    [InlineData(123456789012345680d)]
    [InlineData(Math.PI)]
    [InlineData(double.Epsilon)]
    [InlineData(double.MaxValue)]
    [InlineData(double.MinValue)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void ParityWithStandardFormat(double value) => AssertParity(value);

    [Fact]
    public void ParityWithNegativeZero() => AssertParity(double.NegativeZero);

    [Fact]
    public void ParityAroundRoundingBoundaries()
    {
        for (var i = 0; i < 100_000; i++)
        {
            var boundary = (i + 0.5) / 100;
            AssertParity(boundary);
            AssertParity(-boundary);
            AssertParity(Math.BitIncrement(boundary));
            AssertParity(Math.BitDecrement(boundary));
        }
    }

    [Fact]
    public void ParityOverDecimalDigits()
    {
        foreach (var divisor in new[] { 1d, 10d, 100d, 1000d })
        {
            for (var i = 0; i < 100_000; i++)
            {
                AssertParity(i * 7919L / divisor);
            }
        }
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(12.5)]
    [InlineData(-12.34)]
    [InlineData(Math.PI)]
    public void TooSmallDestinationReturnsFalse(double value)
    {
        Span<char> buffer = stackalloc char[32];

        Assert.True(DoubleFormatter.TryFormat(value, buffer, out var length));
        for (var i = 0; i < length; i++)
        {
            Assert.False(DoubleFormatter.TryFormat(value, buffer[..i], out var written));
            Assert.Equal(0, written);
        }

        Assert.True(DoubleFormatter.TryFormat(value, buffer[..length], out _));

        Assert.True(DoubleFormatter.TryFormatTwoDecimals(value, buffer, out length));
        for (var i = 0; i < length; i++)
        {
            Assert.False(DoubleFormatter.TryFormatTwoDecimals(value, buffer[..i], out var written));
            Assert.Equal(0, written);
        }

        Assert.True(DoubleFormatter.TryFormatTwoDecimals(value, buffer[..length], out _));
    }

    private static void AssertParity(double value)
    {
        Span<char> expected = stackalloc char[400];
        Span<char> actual = stackalloc char[400];

        Assert.True(value.TryFormat(expected, out var expectedLength, default, CultureInfo.InvariantCulture));
        Assert.True(DoubleFormatter.TryFormat(value, actual, out var actualLength));
        Assert.Equal(expected[..expectedLength], actual[..actualLength]);

        Assert.True(value.TryFormat(expected, out expectedLength, TwoDecimalsFormat, CultureInfo.InvariantCulture));
        Assert.True(DoubleFormatter.TryFormatTwoDecimals(value, actual, out actualLength));
        Assert.Equal(expected[..expectedLength], actual[..actualLength]);
    }
}
