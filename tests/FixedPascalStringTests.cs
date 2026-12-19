using System.Runtime.CompilerServices;
using MacOSRoman;

namespace MacTypes.Tests;

/// <summary>
/// The tests every fixed-size Pascal string passes. Each type has a class below that says how to call its members.
/// </summary>
public abstract class FixedPascalStringTests<T> where T : struct, IEquatable<T>, IComparable<T>, ISpanFormattable
{
    protected abstract int Capacity { get; }

    protected abstract int Size { get; }

    protected abstract T Create(ReadOnlySpan<byte> data);

    protected abstract T FromBytes(ReadOnlySpan<byte> bytes);

    protected abstract T FromString(string value, MacRomanVariant variant = MacRomanVariant.Original);

    protected abstract bool TryFromString(string value, out T result);

    protected abstract int Length(T value);

    protected abstract bool IsEmpty(T value);

    protected abstract byte[] Bytes(T value);

    protected abstract byte[] Raw(T value);

    protected abstract T WithLengthByte(T value, byte length);

    protected abstract bool EqualsChars(T value, ReadOnlySpan<char> other);

    protected abstract bool EqualsBytes(T value, ReadOnlySpan<byte> other);

    protected abstract bool EqualsString(T value, string? other);

    protected abstract bool OperatorEquals(T left, T right);

    protected abstract bool OperatorNotEquals(T left, T right);

    protected abstract string ToStringImplicitly(T value);

    protected abstract T FromStringExplicitly(string value);

    protected abstract bool TryFormat(T value, Span<char> destination, out int charsWritten);

    protected abstract string ToString(T value, MacRomanVariant variant);

    private string Longest => new('m', Capacity);

    [Fact]
    public void Size_IsTheLengthByteAndTheCapacity()
    {
        Assert.Equal(Capacity + 1, Size);
        Assert.Equal(Size, Unsafe.SizeOf<T>());
        Assert.Equal(Size, Raw(default).Length);
    }

    [Fact]
    public void Default_IsEmpty()
    {
        T value = default;

        Assert.Equal(0, Length(value));
        Assert.True(IsEmpty(value));
        Assert.Empty(Bytes(value));
        Assert.Equal("", value.ToString());
        Assert.True(EqualsString(value, ""));
    }

    [Fact]
    public void Create_ReadsTheLengthByteAndText()
    {
        T value = Create([3, (byte)'A', 0x8E, (byte)'z']);

        Assert.Equal(3, Length(value));
        Assert.False(IsEmpty(value));
        Assert.Equal([(byte)'A', 0x8E, (byte)'z'], Bytes(value));
        Assert.Equal("Aéz", value.ToString());
    }

    [Fact]
    public void Create_KeepsTheBytesAfterTheText()
    {
        byte[] data = new byte[Size + 3];
        data.AsSpan().Fill(0xEE);
        data[0] = 1;
        data[1] = (byte)'x';

        T value = Create(data);

        Assert.Equal("x", value.ToString());
        Assert.Equal(data[..Size], Raw(value));
    }

    [Fact]
    public void Create_LongestString()
    {
        byte[] data = [(byte)Capacity, .. Enumerable.Repeat((byte)'m', Capacity)];

        Assert.Equal(Longest, Create(data).ToString());
    }

    [Fact]
    public void Create_LengthByteMoreThanCapacity_Throws()
    {
        if (Capacity == byte.MaxValue)
        {
            return;
        }

        byte[] data = new byte[Size + 1];
        data[0] = (byte)(Capacity + 1);

        Assert.Throws<ArgumentException>("data", () => Create(data));
    }

    [Fact]
    public void Create_DataTooShort_Throws()
    {
        Assert.Throws<ArgumentException>("data", () => Create([]));
        Assert.Throws<ArgumentException>("data", () => Create([2, (byte)'a']));
    }

    [Fact]
    public void FromBytes_SetsTheLength()
    {
        T value = FromBytes("Hi\0there"u8);

        Assert.Equal(8, Length(value));
        Assert.Equal("Hi\0there", value.ToString());
        Assert.Equal(8, Raw(value)[0]);
    }

    [Fact]
    public void FromBytes_TooLong_Throws()
    {
        Assert.Throws<ArgumentException>("bytes", () => FromBytes(new byte[Capacity + 1]));
    }

    [Fact]
    public void FromString_EncodesMacOSRoman()
    {
        T value = FromString("Café™");

        Assert.Equal([5, (byte)'C', (byte)'a', (byte)'f', 0x8E, 0xAA], Raw(value)[..6]);
        Assert.Equal("Café™", value.ToString());
    }

    [Fact]
    public void FromString_KeepsNul()
    {
        Assert.Equal("a\0b", FromString("a\0b").ToString());
    }

    [Fact]
    public void FromString_Longest()
    {
        Assert.Equal(Longest, FromString(Longest).ToString());
    }

    [Fact]
    public void FromString_TooLong_Throws()
    {
        Assert.Throws<ArgumentException>("value", () => FromString(Longest + "m"));
        Assert.False(TryFromString(Longest + "m", out T result));
        Assert.Equal(default, result);
    }

    [Fact]
    public void FromString_CharacterMacOSRomanLacks_Throws()
    {
        Assert.Throws<ArgumentException>("value", () => FromString("日"));
        Assert.Throws<ArgumentException>("value", () => FromString("€"));
        Assert.False(TryFromString("a日", out _));
    }

    [Fact]
    public void FromString_EuroVariant()
    {
        T value = FromString("5€", MacRomanVariant.Euro);

        Assert.Equal([2, (byte)'5', 0xDB], Raw(value)[..3]);
        Assert.Equal("5¤", value.ToString());
        Assert.Equal("5€", ToString(value, MacRomanVariant.Euro));
    }

    [Fact]
    public void TryFromString_Succeeds()
    {
        Assert.True(TryFromString("Disk", out T value));
        Assert.Equal("Disk", value.ToString());
    }

    [Fact]
    public void Length_IsLimitedToTheCapacity()
    {
        T value = WithLengthByte(FromString(Longest), byte.MaxValue);

        Assert.Equal(Capacity, Length(value));
        Assert.Equal(Longest, value.ToString());
    }

    [Fact]
    public void Equality_LooksOnlyAtTheText()
    {
        byte[] first = new byte[Size];
        byte[] second = new byte[Size];
        second.AsSpan().Fill(0x55);
        first[0] = second[0] = 2;
        first[1] = second[1] = (byte)'o';
        first[2] = second[2] = (byte)'k';

        T a = Create(first);
        T b = Create(second);

        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.True(OperatorEquals(a, b));
        Assert.False(OperatorNotEquals(a, b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.Equal(0, a.CompareTo(b));
    }

    [Fact]
    public void Equality_DifferentText()
    {
        T a = FromString("ab");
        T b = FromString("abc");

        Assert.False(a.Equals(b));
        Assert.False(OperatorEquals(a, b));
        Assert.True(OperatorNotEquals(a, b));
        Assert.False(a.Equals((object)"ab"));
        Assert.False(a.Equals(null));
    }

    [Fact]
    public void Equals_Characters()
    {
        T value = FromString("Résumé");

        Assert.True(EqualsChars(value, "Résumé"));
        Assert.True(EqualsString(value, "Résumé"));
        Assert.False(EqualsChars(value, "Resume"));
        Assert.False(EqualsChars(value, "Résumé!"));
        Assert.False(EqualsString(value, null));
    }

    [Theory]
    [InlineData("abc", "abc", true)]
    [InlineData("abc", "abd", false)]
    [InlineData("abc", "ab\u00E9", false)]
    [InlineData("caf\u00E9", "caf\u00E9", true)]
    [InlineData("caf\u00E9", "cafe", false)]
    [InlineData("caf\u00E9", "caf\u00C9", false)]
    [InlineData("\u00E9t\u00E9", "\u00E9t\u00E9", true)]
    [InlineData("\u00E9t\u00E9", "\u00E9te", false)]
    [InlineData("ab\u2122d", "ab\u2122d", true)]
    [InlineData("ab\u2122d", "ab\u2122e", false)]
    [InlineData("ab\u2122d", "Ab\u2122d", false)]
    public void Equals_Characters_AsciiAndNot(string text, string other, bool expected)
    {
        Assert.Equal(expected, EqualsChars(FromString(text), other));
    }

    [Fact]
    public void Equals_Bytes()
    {
        T value = FromString("ab");

        Assert.True(EqualsBytes(value, "ab"u8));
        Assert.False(EqualsBytes(value, "abc"u8));
    }

    [Fact]
    public void CompareTo_IsOrdinalOverTheBytes()
    {
        Assert.True(FromString("a").CompareTo(FromString("ab")) < 0);
        Assert.True(FromString("b").CompareTo(FromString("ab")) > 0);
        Assert.True(FromString("Z").CompareTo(FromString("a")) < 0);
        Assert.True(FromString("é").CompareTo(FromString("z")) > 0);
    }

    [Fact]
    public void TryFormat_WritesTheCharacters()
    {
        T value = FromString("π•");
        Span<char> destination = stackalloc char[4];

        Assert.True(TryFormat(value, destination, out int written));
        Assert.Equal(2, written);
        Assert.Equal("π•", destination[..2].ToString());

        Assert.False(TryFormat(value, destination[..1], out written));
        Assert.Equal(0, written);
    }

    [Fact]
    public void Interpolation_UsesTheText()
    {
        T value = FromString("Mac");

        Assert.Equal("[Mac]", $"[{value}]");
        Assert.Equal("Mac", value.ToString(null, null));
    }

    [Fact]
    public void Conversions()
    {
        Assert.Equal("Fonts", ToStringImplicitly(FromStringExplicitly("Fonts")));
    }
}

public class Str15Tests : FixedPascalStringTests<Str15>
{
    protected override int Capacity => Str15.Capacity;
    protected override int Size => Str15.Size;
    protected override Str15 Create(ReadOnlySpan<byte> data) => new(data);
    protected override Str15 FromBytes(ReadOnlySpan<byte> bytes) => Str15.FromBytes(bytes);
    protected override Str15 FromString(string value, MacRomanVariant variant) => Str15.FromString(value, variant);
    protected override bool TryFromString(string value, out Str15 result) => Str15.TryFromString(value, out result);
    protected override int Length(Str15 value) => value.Length;
    protected override bool IsEmpty(Str15 value) => value.IsEmpty;
    protected override byte[] Bytes(Str15 value) => value.Bytes.ToArray();
    protected override byte[] Raw(Str15 value) => value.AsReadOnlySpan().ToArray();
    protected override Str15 WithLengthByte(Str15 value, byte length) { value[0] = length; return value; }
    protected override bool EqualsChars(Str15 value, ReadOnlySpan<char> other) => value.Equals(other);
    protected override bool EqualsBytes(Str15 value, ReadOnlySpan<byte> other) => value.Equals(other);
    protected override bool EqualsString(Str15 value, string? other) => value.Equals(other);
    protected override bool OperatorEquals(Str15 left, Str15 right) => left == right;
    protected override bool OperatorNotEquals(Str15 left, Str15 right) => left != right;
    protected override string ToStringImplicitly(Str15 value) => value;
    protected override Str15 FromStringExplicitly(string value) => (Str15)value;
    protected override bool TryFormat(Str15 value, Span<char> destination, out int charsWritten) => value.TryFormat(destination, out charsWritten);
    protected override string ToString(Str15 value, MacRomanVariant variant) => value.ToString(variant);
}

public class Str27Tests : FixedPascalStringTests<Str27>
{
    protected override int Capacity => Str27.Capacity;
    protected override int Size => Str27.Size;
    protected override Str27 Create(ReadOnlySpan<byte> data) => new(data);
    protected override Str27 FromBytes(ReadOnlySpan<byte> bytes) => Str27.FromBytes(bytes);
    protected override Str27 FromString(string value, MacRomanVariant variant) => Str27.FromString(value, variant);
    protected override bool TryFromString(string value, out Str27 result) => Str27.TryFromString(value, out result);
    protected override int Length(Str27 value) => value.Length;
    protected override bool IsEmpty(Str27 value) => value.IsEmpty;
    protected override byte[] Bytes(Str27 value) => value.Bytes.ToArray();
    protected override byte[] Raw(Str27 value) => value.AsReadOnlySpan().ToArray();
    protected override Str27 WithLengthByte(Str27 value, byte length) { value[0] = length; return value; }
    protected override bool EqualsChars(Str27 value, ReadOnlySpan<char> other) => value.Equals(other);
    protected override bool EqualsBytes(Str27 value, ReadOnlySpan<byte> other) => value.Equals(other);
    protected override bool EqualsString(Str27 value, string? other) => value.Equals(other);
    protected override bool OperatorEquals(Str27 left, Str27 right) => left == right;
    protected override bool OperatorNotEquals(Str27 left, Str27 right) => left != right;
    protected override string ToStringImplicitly(Str27 value) => value;
    protected override Str27 FromStringExplicitly(string value) => (Str27)value;
    protected override bool TryFormat(Str27 value, Span<char> destination, out int charsWritten) => value.TryFormat(destination, out charsWritten);
    protected override string ToString(Str27 value, MacRomanVariant variant) => value.ToString(variant);
}

public class Str31Tests : FixedPascalStringTests<Str31>
{
    protected override int Capacity => Str31.Capacity;
    protected override int Size => Str31.Size;
    protected override Str31 Create(ReadOnlySpan<byte> data) => new(data);
    protected override Str31 FromBytes(ReadOnlySpan<byte> bytes) => Str31.FromBytes(bytes);
    protected override Str31 FromString(string value, MacRomanVariant variant) => Str31.FromString(value, variant);
    protected override bool TryFromString(string value, out Str31 result) => Str31.TryFromString(value, out result);
    protected override int Length(Str31 value) => value.Length;
    protected override bool IsEmpty(Str31 value) => value.IsEmpty;
    protected override byte[] Bytes(Str31 value) => value.Bytes.ToArray();
    protected override byte[] Raw(Str31 value) => value.AsReadOnlySpan().ToArray();
    protected override Str31 WithLengthByte(Str31 value, byte length) { value[0] = length; return value; }
    protected override bool EqualsChars(Str31 value, ReadOnlySpan<char> other) => value.Equals(other);
    protected override bool EqualsBytes(Str31 value, ReadOnlySpan<byte> other) => value.Equals(other);
    protected override bool EqualsString(Str31 value, string? other) => value.Equals(other);
    protected override bool OperatorEquals(Str31 left, Str31 right) => left == right;
    protected override bool OperatorNotEquals(Str31 left, Str31 right) => left != right;
    protected override string ToStringImplicitly(Str31 value) => value;
    protected override Str31 FromStringExplicitly(string value) => (Str31)value;
    protected override bool TryFormat(Str31 value, Span<char> destination, out int charsWritten) => value.TryFormat(destination, out charsWritten);
    protected override string ToString(Str31 value, MacRomanVariant variant) => value.ToString(variant);
}

public class Str32Tests : FixedPascalStringTests<Str32>
{
    protected override int Capacity => Str32.Capacity;
    protected override int Size => Str32.Size;
    protected override Str32 Create(ReadOnlySpan<byte> data) => new(data);
    protected override Str32 FromBytes(ReadOnlySpan<byte> bytes) => Str32.FromBytes(bytes);
    protected override Str32 FromString(string value, MacRomanVariant variant) => Str32.FromString(value, variant);
    protected override bool TryFromString(string value, out Str32 result) => Str32.TryFromString(value, out result);
    protected override int Length(Str32 value) => value.Length;
    protected override bool IsEmpty(Str32 value) => value.IsEmpty;
    protected override byte[] Bytes(Str32 value) => value.Bytes.ToArray();
    protected override byte[] Raw(Str32 value) => value.AsReadOnlySpan().ToArray();
    protected override Str32 WithLengthByte(Str32 value, byte length) { value[0] = length; return value; }
    protected override bool EqualsChars(Str32 value, ReadOnlySpan<char> other) => value.Equals(other);
    protected override bool EqualsBytes(Str32 value, ReadOnlySpan<byte> other) => value.Equals(other);
    protected override bool EqualsString(Str32 value, string? other) => value.Equals(other);
    protected override bool OperatorEquals(Str32 left, Str32 right) => left == right;
    protected override bool OperatorNotEquals(Str32 left, Str32 right) => left != right;
    protected override string ToStringImplicitly(Str32 value) => value;
    protected override Str32 FromStringExplicitly(string value) => (Str32)value;
    protected override bool TryFormat(Str32 value, Span<char> destination, out int charsWritten) => value.TryFormat(destination, out charsWritten);
    protected override string ToString(Str32 value, MacRomanVariant variant) => value.ToString(variant);
}

public class Str63Tests : FixedPascalStringTests<Str63>
{
    protected override int Capacity => Str63.Capacity;
    protected override int Size => Str63.Size;
    protected override Str63 Create(ReadOnlySpan<byte> data) => new(data);
    protected override Str63 FromBytes(ReadOnlySpan<byte> bytes) => Str63.FromBytes(bytes);
    protected override Str63 FromString(string value, MacRomanVariant variant) => Str63.FromString(value, variant);
    protected override bool TryFromString(string value, out Str63 result) => Str63.TryFromString(value, out result);
    protected override int Length(Str63 value) => value.Length;
    protected override bool IsEmpty(Str63 value) => value.IsEmpty;
    protected override byte[] Bytes(Str63 value) => value.Bytes.ToArray();
    protected override byte[] Raw(Str63 value) => value.AsReadOnlySpan().ToArray();
    protected override Str63 WithLengthByte(Str63 value, byte length) { value[0] = length; return value; }
    protected override bool EqualsChars(Str63 value, ReadOnlySpan<char> other) => value.Equals(other);
    protected override bool EqualsBytes(Str63 value, ReadOnlySpan<byte> other) => value.Equals(other);
    protected override bool EqualsString(Str63 value, string? other) => value.Equals(other);
    protected override bool OperatorEquals(Str63 left, Str63 right) => left == right;
    protected override bool OperatorNotEquals(Str63 left, Str63 right) => left != right;
    protected override string ToStringImplicitly(Str63 value) => value;
    protected override Str63 FromStringExplicitly(string value) => (Str63)value;
    protected override bool TryFormat(Str63 value, Span<char> destination, out int charsWritten) => value.TryFormat(destination, out charsWritten);
    protected override string ToString(Str63 value, MacRomanVariant variant) => value.ToString(variant);
}

public class Str255Tests : FixedPascalStringTests<Str255>
{
    protected override int Capacity => Str255.Capacity;
    protected override int Size => Str255.Size;
    protected override Str255 Create(ReadOnlySpan<byte> data) => new(data);
    protected override Str255 FromBytes(ReadOnlySpan<byte> bytes) => Str255.FromBytes(bytes);
    protected override Str255 FromString(string value, MacRomanVariant variant) => Str255.FromString(value, variant);
    protected override bool TryFromString(string value, out Str255 result) => Str255.TryFromString(value, out result);
    protected override int Length(Str255 value) => value.Length;
    protected override bool IsEmpty(Str255 value) => value.IsEmpty;
    protected override byte[] Bytes(Str255 value) => value.Bytes.ToArray();
    protected override byte[] Raw(Str255 value) => value.AsReadOnlySpan().ToArray();
    protected override Str255 WithLengthByte(Str255 value, byte length) { value[0] = length; return value; }
    protected override bool EqualsChars(Str255 value, ReadOnlySpan<char> other) => value.Equals(other);
    protected override bool EqualsBytes(Str255 value, ReadOnlySpan<byte> other) => value.Equals(other);
    protected override bool EqualsString(Str255 value, string? other) => value.Equals(other);
    protected override bool OperatorEquals(Str255 left, Str255 right) => left == right;
    protected override bool OperatorNotEquals(Str255 left, Str255 right) => left != right;
    protected override string ToStringImplicitly(Str255 value) => value;
    protected override Str255 FromStringExplicitly(string value) => (Str255)value;
    protected override bool TryFormat(Str255 value, Span<char> destination, out int charsWritten) => value.TryFormat(destination, out charsWritten);
    protected override string ToString(Str255 value, MacRomanVariant variant) => value.ToString(variant);
}
