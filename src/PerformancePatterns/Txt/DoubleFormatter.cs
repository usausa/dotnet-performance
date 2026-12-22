namespace PerformancePatterns.Txt;

using System.Globalization;

/// <summary>
/// TXT-12: Formatting of a double through integer formatting.
/// A value that is an integer divided by 100 is written as that integer with a decimal point, and every other
/// value falls back to the standard formatting, so the text is the same as the standard one with the invariant culture.
/// </summary>
public static class DoubleFormatter
{
    private const double Scale = 100;

    private const double MaxScaled = 1e15;

    private const double MaxRounded = 1e9;

    private const double RoundingMargin = 1e-6;

    private const string TwoDecimalsFormat = "0.##";

    /// <summary>Same text as the default format (the shortest text that parses back to the same value).</summary>
    public static bool TryFormat(double value, Span<char> destination, out int charsWritten)
    {
        var scaled = value * Scale;
        if (Math.Abs(scaled) < MaxScaled)
        {
            var integer = (long)Math.Round(scaled);
            if (((integer / Scale) == value) && ((integer != 0) || !double.IsNegative(value)))
            {
                return TryFormatScaled(integer, destination, out charsWritten);
            }
        }

        return value.TryFormat(destination, out charsWritten, default, CultureInfo.InvariantCulture);
    }

    /// <summary>Same text as the custom format "0.##". A value too close to a rounding boundary falls back to the standard formatting.</summary>
    public static bool TryFormatTwoDecimals(double value, Span<char> destination, out int charsWritten)
    {
        var scaled = value * Scale;
        if (Math.Abs(scaled) < MaxRounded)
        {
            var rounded = Math.Round(scaled);
            var integer = (long)rounded;
            if ((Math.Abs(scaled - rounded) < (0.5 - RoundingMargin)) && ((integer != 0) || !double.IsNegative(value)))
            {
                return TryFormatScaled(integer, destination, out charsWritten);
            }
        }

        return value.TryFormat(destination, out charsWritten, TwoDecimalsFormat, CultureInfo.InvariantCulture);
    }

    private static bool TryFormatScaled(long scaled, Span<char> destination, out int charsWritten)
    {
        charsWritten = 0;
        var position = 0;
        if (scaled < 0)
        {
            if (destination.IsEmpty)
            {
                return false;
            }

            destination[0] = '-';
            position = 1;
            scaled = -scaled;
        }

        var (quotient, remainder) = Math.DivRem(scaled, 100);
        if (!quotient.TryFormat(destination[position..], out var written, default, CultureInfo.InvariantCulture))
        {
            return false;
        }

        position += written;
        if (remainder != 0)
        {
            var (tens, ones) = Math.DivRem((int)remainder, 10);
            var length = ones == 0 ? 2 : 3;
            var fraction = destination[position..];
            if (fraction.Length < length)
            {
                return false;
            }

            fraction[0] = '.';
            fraction[1] = (char)('0' + tens);
            if (ones != 0)
            {
                fraction[2] = (char)('0' + ones);
            }

            position += length;
        }

        charsWritten = position;
        return true;
    }
}
