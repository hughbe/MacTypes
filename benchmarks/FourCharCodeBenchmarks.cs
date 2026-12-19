using BenchmarkDotNet.Attributes;
using MacTypes.Benchmarks.Legacy;

namespace MacTypes.Benchmarks;

/// <summary>
/// <see cref="FourCharCode"/> against the <c>String4</c> ResourceForkReader had before.
/// </summary>
[MemoryDiagnoser]
public class FourCharCodeBenchmarks
{
    private readonly byte[] _data = "STR#"u8.ToArray();
    private readonly Dictionary<FourCharCode, int> _codes = new() { ["CODE"] = 0, ["STR#"] = 1, ["ICN#"] = 2, ["DLOG"] = 3 };
    private readonly Dictionary<LegacyString4, int> _legacyCodes = new() { ["CODE"] = 0, ["STR#"] = 1, ["ICN#"] = 2, ["DLOG"] = 3 };
    private FourCharCode _code;
    private LegacyString4 _legacy;

    [GlobalSetup]
    public void Setup()
    {
        _code = new FourCharCode(_data);
        _legacy = new LegacyString4(_data);
    }

    [Benchmark(Baseline = true)]
    public LegacyString4 Legacy_Create() => new(_data);

    [Benchmark]
    public FourCharCode Create() => new(_data);

    [Benchmark]
    public string Legacy_ToString() => _legacy.ToString();

    [Benchmark]
    public string ToStringText() => _code.ToString();

    [Benchmark]
    public bool Legacy_EqualsChars() => _legacy.Equals("STR#".AsSpan());

    [Benchmark]
    public bool EqualsChars() => _code.Equals("STR#".AsSpan());

    [Benchmark]
    public int Legacy_Lookup() => _legacyCodes[_legacy];

    [Benchmark]
    public int Lookup() => _codes[_code];

    [Benchmark]
    public LegacyString4 Legacy_FromString() => LegacyString4.FromString("STR#");

    [Benchmark]
    public FourCharCode FromString() => FourCharCode.FromString("STR#");
}
