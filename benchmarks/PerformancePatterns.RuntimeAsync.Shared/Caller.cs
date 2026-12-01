#if RUNTIME_ASYNC_ON
namespace PerformancePatterns.RuntimeAsync.CallerOn;
#else
namespace PerformancePatterns.RuntimeAsync.CallerOff;
#endif

using PerformancePatterns.RuntimeAsync.CalleeOff;

public static class Driver
{
    public const int Reads = 1000;

    public const int Writes = 1000;

    private static readonly Func<int, int> Increment = static x => x + 1;

    private static readonly Func<int, ValueTask<ShapeResult>> Echo = static x => new ValueTask<ShapeResult>(new ShapeResult(x, true));

    public static async Task<int> ReadStreamAsync(IAsyncShapes shapes, bool awaitForm, bool suspend)
    {
        var stream = shapes.CreateStream(awaitForm, suspend);
        var buffer = new byte[1];
        var total = 0;
        for (var i = 0; i < Reads; i++)
        {
            total += await stream.ReadAsync(buffer).ConfigureAwait(false);
        }

        return total;
    }

    public static async Task<int> ResultChainAsync(IAsyncShapes shapes, bool suspend)
    {
        var start = shapes.StartAsync(1, suspend);
        var chained = shapes.MapAsync(shapes.BindAsync(shapes.MapAsync(shapes.BindAsync(shapes.MapAsync(start, Increment), Echo), Increment), Echo), Increment);
        var result = await chained.ConfigureAwait(false);
        return result.Value;
    }

    public static async Task<int> CleanupAsync(IAsyncShapes shapes, bool passThrough, bool suspend) =>
        passThrough
            ? await shapes.QueryPassThroughAsync(suspend).ConfigureAwait(false)
            : await shapes.QueryWithCleanupAsync(suspend).ConfigureAwait(false);

    public static async Task<int> InstrumentedAsync(IAsyncShapes shapes, bool readLocal, bool suspend) =>
        await shapes.ExecuteInstrumentedAsync(suspend, readLocal).ConfigureAwait(false);

    public static async Task<int> WriteManyAsync(IAsyncShapes shapes, bool suspend)
    {
        for (var i = 0; i < Writes; i++)
        {
            await shapes.WriteAsync(1, suspend).ConfigureAwait(false);
        }

        return Writes;
    }

    public static async Task<int> SendAsync(IAsyncShapes shapes, bool suspend) =>
        await shapes.SendAsync(suspend).ConfigureAwait(false);

    public static async Task<int> ChainAsync(IAsyncShapes shapes, int depth, bool suspend) =>
        await shapes.ChainAsync(depth, suspend).ConfigureAwait(false);

    public static async Task<int> CanceledChainAsync(IAsyncShapes shapes, int depth, bool suspend)
    {
        try
        {
            return await shapes.CanceledChainAsync(depth, suspend).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return -1;
        }
    }
}
