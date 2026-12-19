using BenchmarkDotNet.Attributes;
using MacTypes;

namespace MacTypes.Benchmarks;

public class MacTimestampBenchmarks
{
    private readonly byte[] _data = [0x9A, 0x6B, 0x5C, 0x40];
    private readonly DateTime _dateTime = new(1991, 5, 13, 10, 0, 0);

    [Benchmark]
    public DateTime Read() => new MacTimestamp(_data).ToDateTime();

    [Benchmark]
    public uint FromDateTime() => MacTimestamp.FromDateTime(_dateTime).Value;
}
