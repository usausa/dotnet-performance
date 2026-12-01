#if RUNTIME_ASYNC_ON
namespace PerformancePatterns.RuntimeAsync.CalleeOn;
#else
namespace PerformancePatterns.RuntimeAsync.CalleeOff;
#endif

using System.Diagnostics;

#if RUNTIME_ASYNC_ON
using PerformancePatterns.RuntimeAsync.CalleeOff;
#endif

public sealed class AsyncShapes : IAsyncShapes
{
    private static readonly AsyncLocal<string?> Scope = new();

    private long elapsed;

    public int Cleanups { get; private set; }

    public long Written { get; private set; }

    public long Elapsed => elapsed;

    public static string? ScopeName
    {
        get => Scope.Value;
        set => Scope.Value = value;
    }

    public Stream CreateStream(bool awaitForm, bool suspend) =>
        awaitForm ? new AwaitingStream(new LeafStream(suspend)) : new ForwardingStream(new LeafStream(suspend));

    public async ValueTask<ShapeResult> StartAsync(int value, bool suspend) =>
        new(await LeafAsync(value, suspend).ConfigureAwait(false), true);

    public async ValueTask<ShapeResult> MapAsync(ValueTask<ShapeResult> source, Func<int, int> map)
    {
        var result = await source.ConfigureAwait(false);
        return result.IsSuccess ? new ShapeResult(map(result.Value), true) : result;
    }

    public async ValueTask<ShapeResult> BindAsync(ValueTask<ShapeResult> source, Func<int, ValueTask<ShapeResult>> bind)
    {
        var result = await source.ConfigureAwait(false);
        return result.IsSuccess ? await bind(result.Value).ConfigureAwait(false) : result;
    }

    public async Task<int> QueryWithCleanupAsync(bool suspend)
    {
        var connection = new LeafConnection(this, suspend);
        await using (connection.ConfigureAwait(false))
        {
            try
            {
                return await connection.QueryAsync().ConfigureAwait(false);
            }
            finally
            {
                connection.Close();
            }
        }
    }

    public Task<int> QueryPassThroughAsync(bool suspend)
    {
        var connection = new LeafConnection(this, suspend);
        var task = connection.QueryAsync();
        if (task.IsCompletedSuccessfully)
        {
            connection.Close();
            connection.Release();
            return task;
        }

        return AwaitQueryAsync(connection, task);
    }

    public async Task<int> ExecuteInstrumentedAsync(bool suspend, bool readLocal)
    {
        var start = Stopwatch.GetTimestamp();
        var result = await LeafTaskAsync(1, suspend).ConfigureAwait(false);
        Interlocked.Add(ref elapsed, Stopwatch.GetTimestamp() - start);
        if (readLocal && (Scope.Value is not null))
        {
            result++;
        }

        return result;
    }

    public Task WriteAsync(int value, bool suspend) => WriteLeafAsync(value, suspend);

    public ValueTask<int> SendAsync(bool suspend) => SendCoreAsync(suspend);

    public async Task<int> ChainAsync(int depth, bool suspend) =>
        depth == 0 ? await LeafTaskAsync(1, suspend).ConfigureAwait(false) : await ChainAsync(depth - 1, suspend).ConfigureAwait(false) + 1;

    public async Task<int> CanceledChainAsync(int depth, bool suspend)
    {
        if (depth == 0)
        {
            if (suspend)
            {
                await Task.Yield();
            }

            throw new OperationCanceledException();
        }

        return await CanceledChainAsync(depth - 1, suspend).ConfigureAwait(false) + 1;
    }

    private static async ValueTask<int> LeafAsync(int value, bool suspend)
    {
        if (suspend)
        {
            await Task.Yield();
        }

        return value;
    }

    private static async Task<int> LeafTaskAsync(int value, bool suspend)
    {
        if (suspend)
        {
            await Task.Yield();
        }

        return value;
    }

    private static async Task<int> AwaitQueryAsync(LeafConnection connection, Task<int> task)
    {
        try
        {
            return await task.ConfigureAwait(false);
        }
        finally
        {
            connection.Close();
            connection.Release();
        }
    }

    private async Task WriteLeafAsync(int value, bool suspend)
    {
        if (suspend)
        {
            await Task.Yield();
        }

        Written += value;
    }

    private async ValueTask<int> SendCoreAsync(bool suspend)
    {
        var response = await LeafAsync(200, suspend).ConfigureAwait(false);
        return response == 200 ? 1 : 0;
    }

    private sealed class LeafConnection : IAsyncDisposable
    {
        private readonly AsyncShapes owner;

        private readonly bool suspend;

        public LeafConnection(AsyncShapes owner, bool suspend)
        {
            this.owner = owner;
            this.suspend = suspend;
        }

        public Task<int> QueryAsync() => LeafTaskAsync(1, suspend);

        public void Close() => owner.Cleanups++;

        public void Release()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class LeafStream : Stream
    {
        private readonly bool suspend;

        public LeafStream(bool suspend)
        {
            this.suspend = suspend;
        }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            LeafAsync(buffer.Length, suspend);

        public override int Read(byte[] buffer, int offset, int count) => count;

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private abstract class WrappingStream : Stream
    {
        protected WrappingStream(Stream inner)
        {
            Inner = inner;
        }

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        protected Stream Inner { get; }

        public override int Read(byte[] buffer, int offset, int count) => Inner.Read(buffer, offset, count);

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class ForwardingStream : WrappingStream
    {
        public ForwardingStream(Stream inner)
            : base(inner)
        {
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Inner.ReadAsync(buffer, cancellationToken);
    }

    private sealed class AwaitingStream : WrappingStream
    {
        public AwaitingStream(Stream inner)
            : base(inner)
        {
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            await Inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
    }
}
