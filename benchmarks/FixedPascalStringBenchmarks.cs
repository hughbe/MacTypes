using BenchmarkDotNet.Attributes;
using MacTypes.Benchmarks.Legacy;

namespace MacTypes.Benchmarks;

/// <summary>
/// <see cref="Str31"/> against the NUL-terminated <c>String31</c> HfsReader had before, reading a catalog name.
/// </summary>
[MemoryDiagnoser]
public class FixedPascalStringBenchmarks
{
    // A catalog key's name: a length byte, then the name.
    private readonly byte[] _record = PascalString.GetBytes("Read Me — Café Menu");
    private Str31 _a;
    private Str31 _b;
    private LegacyString31 _legacyA;
    private LegacyString31 _legacyB;
    private string _name = "";

    [GlobalSetup]
    public void Setup()
    {
        _a = new Str31(_record);
        _b = new Str31(_record);
        _legacyA = new LegacyString31(_record.AsSpan(1));
        _legacyB = new LegacyString31(_record.AsSpan(1));
        _name = _a.ToString();
    }

    [Benchmark(Baseline = true)]
    public LegacyString31 Legacy_Create() => new(_record.AsSpan(1, _record[0]));

    [Benchmark]
    public Str31 Create() => new(_record);

    [Benchmark]
    public string Legacy_ToString() => _legacyA.ToString();

    [Benchmark]
    public string ToStringText() => _a.ToString();

    [Benchmark]
    public bool Legacy_Equals() => _legacyA.Equals(_legacyB);

    [Benchmark]
    public bool EqualsOther() => _a.Equals(_b);

    [Benchmark]
    public bool Legacy_EqualsChars() => _legacyA.Equals(_name.AsSpan());

    [Benchmark]
    public bool EqualsChars() => _a.Equals(_name.AsSpan());

    [Benchmark]
    public int Legacy_GetHashCode() => _legacyA.GetHashCode();

    [Benchmark]
    public int HashCode() => _a.GetHashCode();

    [Benchmark]
    public Str31 FromString() => Str31.FromString(_name);
}
