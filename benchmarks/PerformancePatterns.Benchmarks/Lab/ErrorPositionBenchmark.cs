namespace PerformancePatterns.Benchmarks.Lab;

using System.Text;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ErrorPositionBenchmark
{
    private const string WhiteSpaces = " \t\r\n";

    private string text = default!;

    [GlobalSetup]
    public void Setup()
    {
        var builder = new StringBuilder();
        for (var i = 0; i < 100; i++)
        {
            builder.Append(' ', 8).Append("name").Append(i).Append(" value").Append(i).Append(";\r\n");
        }

        text = builder.ToString();
    }

    [Benchmark(Baseline = true)]
    public int TrackWhileReading()
    {
        var source = text.AsSpan();
        var tokens = 0;
        var line = 0;
        var lineStart = 0;
        var i = 0;
        while (i < source.Length)
        {
            var c = source[i];
            if (c == '\n')
            {
                line++;
                lineStart = i + 1;
                i++;
            }
            else if ((c == ' ') || (c == '\t') || (c == '\r'))
            {
                i++;
            }
            else
            {
                tokens++;
                i += TokenLength(source[i..]);
            }
        }

        return tokens + line + lineStart;
    }

    [Benchmark]
    public int OffsetOnly()
    {
        var source = text.AsSpan();
        var tokens = 0;
        var i = 0;
        while (i < source.Length)
        {
            var c = source[i];
            if ((c == ' ') || (c == '\t') || (c == '\r') || (c == '\n'))
            {
                i++;
            }
            else
            {
                tokens++;
                i += TokenLength(source[i..]);
            }
        }

        return tokens + i;
    }

    [Benchmark]
    public int OffsetOnlyWithSearch()
    {
        var source = text.AsSpan();
        var tokens = 0;
        var i = 0;
        while (i < source.Length)
        {
            var skip = source[i..].IndexOfAnyExcept(WhiteSpaces);
            if (skip < 0)
            {
                break;
            }

            i += skip;
            tokens++;
            i += TokenLength(source[i..]);
        }

        return tokens + source.Length;
    }

    [Benchmark]
    public int LocateOnce()
    {
        var (line, column) = Locate(text, text.Length - 2);
        return line + column;
    }

    public static void Verify()
    {
        var benchmark = new ErrorPositionBenchmark();
        benchmark.Setup();
        var length = benchmark.text.Length;
        var tokens = benchmark.OffsetOnly() - length;
        if ((benchmark.OffsetOnlyWithSearch() != (tokens + length)) || (benchmark.TrackWhileReading() != (tokens + 100 + length)))
        {
            throw new InvalidOperationException("Verify failed. ErrorPosition");
        }

        var line = 0;
        var lineStart = 0;
        for (var i = 0; i < length; i++)
        {
            if (Locate(benchmark.text, i) != (line, i - lineStart))
            {
                throw new InvalidOperationException($"Verify failed. ErrorPosition locate. index=[{i}]");
            }

            if (benchmark.text[i] == '\n')
            {
                line++;
                lineStart = i + 1;
            }
        }
    }

    private static (int Line, int Column) Locate(ReadOnlySpan<char> source, int offset)
    {
        var head = source[..offset];
        return (head.Count('\n'), offset - (head.LastIndexOf('\n') + 1));
    }

    private static int TokenLength(ReadOnlySpan<char> source)
    {
        if (source[0] == ';')
        {
            return 1;
        }

        var i = 1;
        while ((i < source.Length) && char.IsAsciiLetterOrDigit(source[i]))
        {
            i++;
        }

        return i;
    }
}
