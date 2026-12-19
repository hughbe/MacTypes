using BenchmarkDotNet.Attributes;
using MacTypes;

namespace MacTypes.Benchmarks;

[MemoryDiagnoser]
public class PascalStringBenchmarks
{
    private readonly byte[] _data = PascalString.GetBytes("Microsoft Excel Settings (1.5) • Préférences");
    private readonly byte[] _destination = new byte[256];
    private readonly string _value = "Microsoft Excel Settings (1.5) • Préférences";

    [Benchmark]
    public string Read() => PascalString.Read(_data);

    [Benchmark]
    public int ReadBytes() => PascalString.ReadBytes(_data, out _).Length;

    [Benchmark]
    public int Write() => PascalString.Write(_value, _destination);

    [Benchmark]
    public byte[] GetBytes() => PascalString.GetBytes(_value);
}
