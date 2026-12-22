namespace PerformancePatterns.Benchmarks.Lab;

internal struct PseudoSequence(ulong seed)
{
    private ulong state = seed;

    public ulong Next()
    {
        state += 0x9E3779B97F4A7C15;
        var value = state;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EB;
        return value ^ (value >> 31);
    }

    public int Next(int maxValue) => (int)(Next() % (uint)maxValue);

    public double NextDouble() => (Next() >> 11) * (1.0 / (1UL << 53));
}
