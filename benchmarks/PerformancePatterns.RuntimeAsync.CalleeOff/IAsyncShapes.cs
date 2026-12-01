namespace PerformancePatterns.RuntimeAsync.CalleeOff;

public interface IAsyncShapes
{
    Stream CreateStream(bool awaitForm, bool suspend);

    ValueTask<ShapeResult> StartAsync(int value, bool suspend);

    ValueTask<ShapeResult> MapAsync(ValueTask<ShapeResult> source, Func<int, int> map);

    ValueTask<ShapeResult> BindAsync(ValueTask<ShapeResult> source, Func<int, ValueTask<ShapeResult>> bind);

    Task<int> QueryWithCleanupAsync(bool suspend);

    Task<int> QueryPassThroughAsync(bool suspend);

    Task<int> ExecuteInstrumentedAsync(bool suspend, bool readLocal);

    Task WriteAsync(int value, bool suspend);

    ValueTask<int> SendAsync(bool suspend);

    Task<int> ChainAsync(int depth, bool suspend);

    Task<int> CanceledChainAsync(int depth, bool suspend);

    int Cleanups { get; }

    long Written { get; }
}

public readonly record struct ShapeResult(int Value, bool IsSuccess);
