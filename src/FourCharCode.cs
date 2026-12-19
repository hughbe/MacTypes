using System.Diagnostics.CodeAnalysis;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MacOSRoman;

namespace MacTypes;

/// <summary>
/// The Toolbox's <c>FourCharCode</c>, which <c>OSType</c> and <c>ResType</c> also name: four bytes that read as four
/// Mac OS Roman characters, such as a file type (<c>TEXT</c>), a creator (<c>ttxt</c>) or a resource type
/// (<c>STR#</c>). It is stored as its four bytes, in the order a file holds them, without allocating.
/// </summary>
/// <remarks>
/// A code always has four characters: a NUL byte is a character like any other, so the code of 0x00000000 converts to
/// four NUL characters and back.
/// </remarks>
[InlineArray(Size)]
public struct FourCharCode : ISpanFormattable, IEquatable<FourCharCode>, IComparable<FourCharCode>
{
    /// <summary>
    /// The size of a code in bytes.
    /// </summary>
    public const int Size = 4;

    private byte _element0;

    /// <summary>
    /// Initializes a new instance of the <see cref="FourCharCode"/> struct from the first four bytes of a span.
    /// </summary>
    /// <param name="data">The bytes, at least four.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="data"/> is shorter than four bytes.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public FourCharCode(ReadOnlySpan<byte> data)
    {
        if (data.Length < Size)
        {
            ThrowTooShort(nameof(data));
        }

        Unsafe.As<byte, uint>(ref _element0) = Unsafe.ReadUnaligned<uint>(ref MemoryMarshal.GetReference(data));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FourCharCode"/> struct from its value as a number, such as
    /// <c>0x54455854</c> for <c>TEXT</c>.
    /// </summary>
    /// <param name="value">The code as a big-endian 32-bit number.</param>
    public FourCharCode(uint value)
    {
        BinaryPrimitives.WriteUInt32BigEndian(AsSpan(), value);
    }

    /// <summary>
    /// Gets the code as a big-endian 32-bit number, as the Toolbox holds an <c>OSType</c>: <c>TEXT</c> is
    /// <c>0x54455854</c>.
    /// </summary>
    public readonly uint Value => BinaryPrimitives.ReadUInt32BigEndian(AsReadOnlySpan());

    /// <summary>
    /// Creates a code from four characters, encoded as Mac OS Roman.
    /// </summary>
    /// <param name="value">The four characters.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode with.</param>
    /// <returns>The code.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> isn't four characters, or has a
    /// character that Mac OS Roman doesn't have.</exception>
    public static FourCharCode FromString(ReadOnlySpan<char> value, MacRomanVariant variant = MacRomanVariant.Original)
    {
        if (value.Length != Size)
        {
            throw new ArgumentException($"A four-character code has {Size} characters, not {value.Length}.", nameof(value));
        }

        PascalString.Validate(value, Size, variant, nameof(value));
        var result = new FourCharCode();
        MacRoman.GetBytes(value, result.AsSpan(), variant);
        return result;
    }

    /// <summary>
    /// Creates a code from four characters, encoded as Mac OS Roman, if they make one.
    /// </summary>
    /// <param name="value">The characters.</param>
    /// <param name="result">The code; 0 when the characters don't make one.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode with.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> is four characters that Mac OS Roman has.</returns>
    public static bool TryFromString(ReadOnlySpan<char> value, out FourCharCode result, MacRomanVariant variant = MacRomanVariant.Original)
    {
        result = default;
        if (value.Length != Size || !MacRoman.CanEncode(value, variant))
        {
            return false;
        }

        MacRoman.GetBytes(value, result.AsSpan(), variant);
        return true;
    }

    /// <summary>
    /// Gets a span over the four bytes.
    /// </summary>
    /// <returns>The span.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnscopedRef]
    public Span<byte> AsSpan() => MemoryMarshal.CreateSpan(ref _element0, Size);

    /// <summary>
    /// Gets a read-only span over the four bytes.
    /// </summary>
    /// <returns>The span.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnscopedRef]
    public readonly ReadOnlySpan<byte> AsReadOnlySpan() => MemoryMarshal.CreateReadOnlySpan(ref Unsafe.AsRef(in _element0), Size);

    /// <summary>
    /// Writes the four bytes to a span.
    /// </summary>
    /// <param name="destination">The destination, at least four bytes.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="destination"/> is shorter than four bytes.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly void WriteTo(Span<byte> destination)
    {
        if (destination.Length < Size)
        {
            ThrowTooShort(nameof(destination));
        }

        Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), Raw);
    }

    /// <summary>
    /// Decodes the four characters into a span without allocating.
    /// </summary>
    /// <param name="destination">The destination.</param>
    /// <param name="charsWritten">The number of characters written: 4, or 0 when the destination is too short.</param>
    /// <param name="variant">Which version of Mac OS Roman to decode with.</param>
    /// <returns><see langword="true"/> when the destination had room for four characters.</returns>
    public readonly bool TryFormat(Span<char> destination, out int charsWritten, MacRomanVariant variant = MacRomanVariant.Original)
    {
        if (destination.Length < Size)
        {
            charsWritten = 0;
            return false;
        }

        charsWritten = MacRoman.GetChars(AsReadOnlySpan(), destination, variant);
        return true;
    }

    /// <inheritdoc/>
    readonly bool ISpanFormattable.TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
        TryFormat(destination, out charsWritten);

    /// <inheritdoc/>
    readonly string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString();

    /// <summary>
    /// Decodes the four characters.
    /// </summary>
    /// <param name="variant">Which version of Mac OS Roman to decode with.</param>
    /// <returns>The four characters.</returns>
    public readonly string ToString(MacRomanVariant variant) => MacRoman.GetString(AsReadOnlySpan(), variant);

    /// <inheritdoc/>
    public override readonly string ToString() => MacRoman.GetString(AsReadOnlySpan());

    /// <summary>
    /// Determines whether the code is the given four characters, without allocating.
    /// </summary>
    /// <param name="other">The characters.</param>
    /// <param name="variant">Which version of Mac OS Roman to decode the code with.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    public readonly bool Equals(ReadOnlySpan<char> other, MacRomanVariant variant = MacRomanVariant.Original)
    {
        if (other.Length != Size)
        {
            return false;
        }

        ReadOnlySpan<byte> bytes = AsReadOnlySpan();
        for (int i = 0; i < Size; i++)
        {
            if (MacRoman.GetChar(bytes[i], variant) != other[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether the code is the given string, without allocating.
    /// </summary>
    /// <param name="other">The string.</param>
    /// <returns><see langword="true"/> when they are the same; <see langword="false"/> when
    /// <paramref name="other"/> is <see langword="null"/>.</returns>
    public readonly bool Equals(string? other) => other is not null && Equals(other.AsSpan());

    /// <summary>
    /// Determines whether the code is the given four bytes.
    /// </summary>
    /// <param name="other">The bytes.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    public readonly bool Equals(ReadOnlySpan<byte> other) => AsReadOnlySpan().SequenceEqual(other);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly bool Equals(FourCharCode other) => Raw == other.Raw;

    /// <inheritdoc/>
    public override readonly bool Equals(object? obj) => obj is FourCharCode other && Equals(other);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override readonly int GetHashCode() => (int)Raw;

    /// <summary>
    /// Compares two codes by their bytes, which orders them as <see cref="Value"/> does.
    /// </summary>
    /// <param name="other">The other code.</param>
    /// <returns>Less than 0 when this code comes first, 0 when they are the same, and more than 0 when the other comes
    /// first.</returns>
    public readonly int CompareTo(FourCharCode other) => Value.CompareTo(other.Value);

    /// <summary>
    /// Determines whether two codes are the same.
    /// </summary>
    /// <param name="left">The first code.</param>
    /// <param name="right">The second code.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    public static bool operator ==(FourCharCode left, FourCharCode right) => left.Equals(right);

    /// <summary>
    /// Determines whether two codes differ.
    /// </summary>
    /// <param name="left">The first code.</param>
    /// <param name="right">The second code.</param>
    /// <returns><see langword="true"/> when they differ.</returns>
    public static bool operator !=(FourCharCode left, FourCharCode right) => !left.Equals(right);

    /// <summary>
    /// Decodes the four characters of a code.
    /// </summary>
    /// <param name="value">The code.</param>
    public static implicit operator string(FourCharCode value) => value.ToString();

    /// <summary>
    /// Encodes four characters as a code, as <see cref="FromString"/> does, so that a literal such as
    /// <c>"STR#"</c> can be passed where a code is wanted.
    /// </summary>
    /// <param name="value">The four characters.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> isn't four characters, or has a
    /// character that Mac OS Roman doesn't have.</exception>
    public static implicit operator FourCharCode(string value) => FromString(value);

    // The four bytes as a number in the machine's byte order, for comparing and hashing.
    private readonly uint Raw
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Unsafe.As<byte, uint>(ref Unsafe.AsRef(in _element0));
    }

    private static void ThrowTooShort(string paramName) =>
        throw new ArgumentException($"A four-character code takes {Size} bytes.", paramName);
}
