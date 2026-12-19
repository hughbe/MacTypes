using MacOSRoman;

namespace MacTypes.Tests;

public class PascalStringTests
{
    [Fact]
    public void Read_ReadsTheLengthAndText()
    {
        byte[] data = [5, (byte)'H', (byte)'e', (byte)'l', (byte)'l', (byte)'o', 0xFF];

        Assert.Equal("Hello", PascalString.Read(data, out int bytesRead));
        Assert.Equal(6, bytesRead);
        Assert.Equal("Hello", PascalString.Read(data));
    }

    [Fact]
    public void Read_Empty()
    {
        Assert.Equal("", PascalString.Read([0], out int bytesRead));
        Assert.Equal(1, bytesRead);
    }

    [Fact]
    public void Read_DecodesMacOSRoman()
    {
        byte[] data = [4, 0x8E, 0xAA, 0xF0, 0xDB];

        Assert.Equal("é™\uF8FF¤", PascalString.Read(data));
        Assert.Equal("é™\uF8FF€", PascalString.Read(data, variant: MacRomanVariant.Euro));
    }

    [Fact]
    public void Read_WordLength()
    {
        byte[] data = [0x01, 0x00, .. Enumerable.Repeat((byte)'w', 256)];

        Assert.Equal(new string('w', 256), PascalString.Read(data, out int bytesRead, PascalLengthSize.Word));
        Assert.Equal(258, bytesRead);
    }

    [Fact]
    public void Read_TooShort_Throws()
    {
        Assert.Throws<ArgumentException>("data", () => PascalString.Read([]));
        Assert.Throws<ArgumentException>("data", () => PascalString.Read([3, (byte)'a', (byte)'b']));
        Assert.Throws<ArgumentException>("data", () => PascalString.Read([0], PascalLengthSize.Word));
        Assert.Throws<ArgumentException>("data", () => PascalString.Read([0, 1], PascalLengthSize.Word));
    }

    [Fact]
    public void TryRead()
    {
        Assert.True(PascalString.TryRead([2, (byte)'o', (byte)'k'], out string? value, out int bytesRead));
        Assert.Equal("ok", value);
        Assert.Equal(3, bytesRead);

        Assert.False(PascalString.TryRead([2, (byte)'o'], out value, out bytesRead));
        Assert.Null(value);
        Assert.Equal(0, bytesRead);
    }

    [Fact]
    public void ReadBytes_SlicesTheText()
    {
        byte[] data = [2, 0xAA, 0x00, 9];

        ReadOnlySpan<byte> bytes = PascalString.ReadBytes(data, out int bytesRead);

        Assert.Equal([0xAA, 0x00], bytes.ToArray());
        Assert.Equal(3, bytesRead);
        Assert.False(PascalString.TryReadBytes(data.AsSpan(0, 2), out bytes, out bytesRead));
        Assert.True(bytes.IsEmpty);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Hello")]
    [InlineData("Café ™ π")]
    [InlineData("a\0b")]
    public void GetBytes_RoundTrips(string value)
    {
        byte[] data = PascalString.GetBytes(value);

        Assert.Equal(1 + value.Length, data.Length);
        Assert.Equal(data.Length, PascalString.GetByteCount(value));
        Assert.Equal(value.Length, data[0]);
        Assert.Equal(value, PascalString.Read(data));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Hello")]
    public void GetBytes_WordLength_RoundTrips(string value)
    {
        byte[] data = PascalString.GetBytes(value, PascalLengthSize.Word);

        Assert.Equal(2 + value.Length, data.Length);
        Assert.Equal(value, PascalString.Read(data, PascalLengthSize.Word));
    }

    [Fact]
    public void GetBytes_Longest()
    {
        string longest = new('x', PascalString.MaxLength);

        Assert.Equal(longest, PascalString.Read(PascalString.GetBytes(longest)));
        Assert.Throws<ArgumentException>("value", () => PascalString.GetBytes(longest + "x"));
        Assert.Throws<ArgumentException>("value", () => PascalString.GetByteCount(longest + "x"));

        string longer = new('x', 300);
        Assert.Equal([0x01, 0x2C], PascalString.GetBytes(longer, PascalLengthSize.Word)[..2]);
        Assert.Throws<ArgumentException>("value", () => PascalString.GetBytes(new string('x', PascalString.MaxWordLength + 1), PascalLengthSize.Word));
    }

    [Fact]
    public void GetBytes_CharacterMacOSRomanLacks_Throws()
    {
        var exception = Assert.Throws<ArgumentException>("value", () => PascalString.GetBytes("ab日"));
        Assert.Contains("U+65E5", exception.Message);
        Assert.Contains("index 2", exception.Message);
        Assert.Throws<ArgumentException>("value", () => PascalString.GetBytes("€"));
    }

    [Fact]
    public void GetBytes_EuroVariant()
    {
        Assert.Equal([1, 0xDB], PascalString.GetBytes("€", variant: MacRomanVariant.Euro));
    }

    [Fact]
    public void Write_IntoASpan()
    {
        Span<byte> destination = stackalloc byte[6];
        destination.Fill(0xFF);

        Assert.Equal(3, PascalString.Write("ab", destination));
        Assert.Equal([2, (byte)'a', (byte)'b', 0xFF], destination[..4].ToArray());

        Assert.Equal(4, PascalString.Write("ab", destination, PascalLengthSize.Word));
        Assert.Equal([0, 2, (byte)'a', (byte)'b', 0xFF], destination[..5].ToArray());
    }

    [Fact]
    public void Write_ShortDestination_Throws()
    {
        Assert.Throws<ArgumentException>("destination", () => PascalString.Write("abc", new byte[3]));
    }

    [Fact]
    public void TryWrite()
    {
        byte[] destination = new byte[3];

        Assert.True(PascalString.TryWrite("ab", destination, out int bytesWritten));
        Assert.Equal(3, bytesWritten);
        Assert.Equal([2, (byte)'a', (byte)'b'], destination);

        Assert.False(PascalString.TryWrite("abc", destination, out bytesWritten));
        Assert.Equal(0, bytesWritten);
        Assert.Throws<ArgumentException>("value", () => PascalString.TryWrite("日", destination, out _));
    }

    [Fact]
    public void LengthSizeOutOfRange_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>("lengthSize", () => PascalString.GetByteCount("a", (PascalLengthSize)3));
    }
}
