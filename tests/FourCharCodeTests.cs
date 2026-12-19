using System.Runtime.CompilerServices;
using MacOSRoman;

namespace MacTypes.Tests;

public class FourCharCodeTests
{
    [Fact]
    public void Size_IsFourBytes()
    {
        Assert.Equal(4, FourCharCode.Size);
        Assert.Equal(4, Unsafe.SizeOf<FourCharCode>());
    }

    [Fact]
    public void Create_ReadsTheFirstFourBytes()
    {
        var code = new FourCharCode("TEXTmore"u8);

        Assert.Equal("TEXT", code.ToString());
        Assert.Equal(0x54455854u, code.Value);
        Assert.Equal("TEXT"u8.ToArray(), code.AsReadOnlySpan().ToArray());
    }

    [Fact]
    public void Create_TooShort_Throws()
    {
        Assert.Throws<ArgumentException>("data", () => new FourCharCode("TEX"u8));
    }

    [Fact]
    public void Create_FromValue()
    {
        var code = new FourCharCode(0x53545223);

        Assert.Equal("STR#", code.ToString());
        Assert.Equal(0x53545223u, code.Value);
    }

    [Fact]
    public void FromString_EncodesMacOSRoman()
    {
        FourCharCode code = FourCharCode.FromString("\u001FN•t");

        Assert.Equal([0x1F, (byte)'N', 0xA5, (byte)'t'], code.AsReadOnlySpan().ToArray());
        Assert.Equal("\u001FN•t", code.ToString());
    }

    [Fact]
    public void FromString_KeepsSpacesAndNuls()
    {
        Assert.Equal("STR ", FourCharCode.FromString("STR ").ToString());
        Assert.Equal("\0\0\0\0", default(FourCharCode).ToString());
        Assert.Equal(default, FourCharCode.FromString("\0\0\0\0"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("STR")]
    [InlineData("TEXTS")]
    [InlineData("日本語x")]
    [InlineData("€uro")]
    public void FromString_NotFourMacOSRomanCharacters_Throws(string value)
    {
        Assert.Throws<ArgumentException>("value", () => FourCharCode.FromString(value));
        Assert.False(FourCharCode.TryFromString(value, out FourCharCode result));
        Assert.Equal(default, result);
    }

    [Fact]
    public void FromString_EuroVariant()
    {
        FourCharCode code = FourCharCode.FromString("€uro", MacRomanVariant.Euro);

        Assert.Equal(0xDB, code[0]);
        Assert.Equal("¤uro", code.ToString());
        Assert.Equal("€uro", code.ToString(MacRomanVariant.Euro));
    }

    [Fact]
    public void Conversions()
    {
        FourCharCode code = "APPL";
        string text = code;

        Assert.Equal("APPL", text);
        Assert.Throws<ArgumentException>("value", () => { FourCharCode bad = "APP"; });
    }

    [Fact]
    public void Equality()
    {
        FourCharCode a = "TEXT";
        FourCharCode b = new("TEXT"u8);
        FourCharCode c = "text";

        Assert.True(a.Equals(b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.False(a.Equals(c));
        Assert.True(a != c);
        Assert.False(a.Equals((object)"TEXT"));
    }

    [Fact]
    public void Equals_CharactersAndBytes()
    {
        FourCharCode code = "STR#";

        Assert.True(code.Equals("STR#"));
        Assert.True(code.Equals("STR#".AsSpan()));
        Assert.False(code.Equals("STR"));
        Assert.False(code.Equals((string?)null));
        Assert.True(code.Equals("STR#"u8));
        Assert.False(code.Equals("STR"u8));
    }

    [Fact]
    public void CompareTo_OrdersByValue()
    {
        FourCharCode[] codes = ["ZZZZ", "AAAA", "aaaa", "\0\0\0\u0001", "é   "];

        Array.Sort(codes);

        Assert.Equal(["\0\0\0\u0001", "AAAA", "ZZZZ", "aaaa", "é   "], codes.Select(c => c.ToString()));
    }

    [Fact]
    public void WriteTo_WritesTheBytes()
    {
        byte[] destination = [9, 9, 9, 9, 9];

        ((FourCharCode)"MOOV").WriteTo(destination);

        Assert.Equal("MOOV"u8.ToArray(), destination[..4]);
        Assert.Equal(9, destination[4]);
        Assert.Throws<ArgumentException>("destination", () => ((FourCharCode)"MOOV").WriteTo(new byte[3]));
    }

    [Fact]
    public void TryFormat()
    {
        FourCharCode code = "ICN#";
        Span<char> destination = stackalloc char[4];

        Assert.True(code.TryFormat(destination, out int written));
        Assert.Equal(4, written);
        Assert.Equal("ICN#", destination.ToString());
        Assert.False(code.TryFormat(destination[..3], out written));
        Assert.Equal(0, written);
        Assert.Equal("[ICN#]", $"[{code}]");
    }

    [Fact]
    public void Dictionary_FindsCodesBuiltDifferently()
    {
        var types = new Dictionary<FourCharCode, int> { ["CODE"] = 1, ["DATA"] = 2 };

        Assert.Equal(2, types[new FourCharCode("DATA"u8)]);
    }
}
