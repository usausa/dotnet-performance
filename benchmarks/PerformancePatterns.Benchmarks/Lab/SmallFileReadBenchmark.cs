namespace PerformancePatterns.Benchmarks.Lab;

using System.Buffers;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class SmallFileReadBenchmark
{
    private string path = default!;

    [Params(1024, 16 * 1024, 256 * 1024)]
    public int Size { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var content = new byte[Size];
        for (var i = 0; i < content.Length; i++)
        {
            content[i] = (byte)i;
        }

        File.WriteAllBytes(path, content);
    }

    [GlobalCleanup]
    public void Cleanup() => File.Delete(path);

    [Benchmark(Baseline = true)]
    public async Task<int> ReadAllBytesAsync()
    {
        var content = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
        return content.Length + content[^1];
    }

    [Benchmark]
    public int ReadAllBytes()
    {
        var content = File.ReadAllBytes(path);
        return content.Length + content[^1];
    }

    [Benchmark]
    public async Task<int> PooledStreamAsync()
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 0, FileOptions.Asynchronous);
        await using (stream.ConfigureAwait(false))
        {
            var length = (int)stream.Length;
            var buffer = ArrayPool<byte>.Shared.Rent(length);
            await stream.ReadExactlyAsync(buffer.AsMemory(0, length)).ConfigureAwait(false);
            var result = length + buffer[length - 1];
            ArrayPool<byte>.Shared.Return(buffer);
            return result;
        }
    }

    [Benchmark]
    public int PooledRandomAccess()
    {
        using var handle = File.OpenHandle(path);
        var length = (int)RandomAccess.GetLength(handle);
        var buffer = ArrayPool<byte>.Shared.Rent(length);
        var total = 0;
        while (total < length)
        {
            var read = RandomAccess.Read(handle, buffer.AsSpan(total, length - total), total);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        var result = total + buffer[total - 1];
        ArrayPool<byte>.Shared.Return(buffer);
        return result;
    }

    public static void Verify()
    {
        var benchmark = new SmallFileReadBenchmark { Size = 5000 };
        benchmark.Setup();
        try
        {
            var expected = benchmark.ReadAllBytes();
            if ((benchmark.ReadAllBytesAsync().GetAwaiter().GetResult() != expected) ||
                (benchmark.PooledStreamAsync().GetAwaiter().GetResult() != expected) ||
                (benchmark.PooledRandomAccess() != expected))
            {
                throw new InvalidOperationException("Verify failed. SmallFileRead");
            }
        }
        finally
        {
            benchmark.Cleanup();
        }
    }
}
