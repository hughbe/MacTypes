using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MacOSRoman;

namespace MacTypes.Benchmarks.Legacy;

/// <summary>
/// ResourceForkReader's String4 before MacTypes, kept as a baseline.
/// </summary>
[InlineArray(Size)]
public struct LegacyString4 : ISpanFormattable, IEquatable<LegacyString4>
{
    /// <summary>
    /// Gets the size of the string in bytes.
    /// </summary>
    public const int Size = 4;

    /// <summary>
    /// The first element of the array.
    /// </summary>
    private byte _element0;

    /// <summary>
    /// Initializes a new instance of the <see cref="LegacyString4"/> struct.
    /// </summary>
    /// <param name="data">The span containing the string bytes.</param>
    /// <exception cref="ArgumentException">Thrown when the data span length is not equal to <see cref="Size"/>.</exception>
    public LegacyString4(ReadOnlySpan<byte> data)
    {
        if (data.Length != Size)
        {
            throw new ArgumentException($"Data span must be exactly {Size} bytes long.", nameof(data));
        }

        data.CopyTo(AsSpan());
    }

    /// <summary>
    /// Gets the length of the string (excluding null terminator).
    /// </summary>
    public readonly int Length
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            ReadOnlySpan<byte> span = AsReadOnlySpan();
            int length = span.IndexOf((byte)0);
            return length < 0 ? span.Length : length;
        }
    }

    /// <summary>
    /// Gets a span over the elements of the array.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<byte> AsSpan() =>
        MemoryMarshal.CreateSpan(ref _element0, Size);

    /// <summary>
    /// Gets a read-only span over the elements of the array.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly ReadOnlySpan<byte> AsReadOnlySpan() =>
        MemoryMarshal.CreateReadOnlySpan(ref Unsafe.AsRef(in _element0), Size);

    /// <summary>
    /// Attempts to format the string into the provided span without allocating.
    /// </summary>
    /// <param name="destination">The span to write the string to.</param>
    /// <param name="charsWritten">When this method returns, contains the number of characters written.</param>
    /// <returns>true if the formatting was successful; otherwise, false.</returns>
    public readonly bool TryFormat(Span<char> destination, out int charsWritten)
    {
        ReadOnlySpan<byte> span = AsReadOnlySpan();
        int length = Length;

        if (destination.Length < length)
        {
            charsWritten = 0;
            return false;
        }

        MacRoman.GetChars(span[..length], destination);

        charsWritten = length;
        return true;
    }

    /// <inheritdoc/>
    readonly bool ISpanFormattable.TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
        TryFormat(destination, out charsWritten);

    /// <inheritdoc/>
    readonly string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString();

    /// <inheritdoc/>
    public override readonly string ToString()
    {
        ReadOnlySpan<byte> span = AsReadOnlySpan();
        int length = Length;

        return MacRoman.GetString(span[..length]);
    }

    /// <summary>
    /// Determines whether this string equals the specified character span without allocating.
    /// </summary>
    /// <param name="other">The character span to compare with.</param>
    /// <returns>true if the strings are equal; otherwise, false.</returns>
    public readonly bool Equals(ReadOnlySpan<char> other)
    {
        int length = Length;
        if (other.Length != length)
        {
            return false;
        }

        ReadOnlySpan<byte> span = AsReadOnlySpan();
        for (int i = 0; i < length; i++)
        {
            if (MacRoman.GetChar(span[i]) != other[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether this string equals the specified Mac OS Roman bytes without allocating.
    /// </summary>
    /// <param name="other">The byte span to compare with.</param>
    /// <returns>true if the strings are equal; otherwise, false.</returns>
    public readonly bool Equals(ReadOnlySpan<byte> other)
    {
        int length = Length;
        if (other.Length != length)
        {
            return false;
        }

        return AsReadOnlySpan()[..length].SequenceEqual(other);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly bool Equals(LegacyString4 other) =>
        Unsafe.As<LegacyString4, uint>(ref Unsafe.AsRef(in this)) == Unsafe.As<LegacyString4, uint>(ref Unsafe.AsRef(in other));

    /// <inheritdoc/>
    public override readonly bool Equals(object? obj) =>
        obj is LegacyString4 other && Equals(other);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override readonly int GetHashCode() =>
        Unsafe.As<LegacyString4, int>(ref Unsafe.AsRef(in this));

    /// <summary>
    /// Determines whether two <see cref="LegacyString4"/> instances are equal.
    /// </summary>
    public static bool operator ==(LegacyString4 left, LegacyString4 right) => left.Equals(right);

    /// <summary>
    /// Determines whether two <see cref="LegacyString4"/> instances are not equal.
    /// </summary>
    public static bool operator !=(LegacyString4 left, LegacyString4 right) => !left.Equals(right);

    /// <summary>
    /// Creates a <see cref="LegacyString4"/> from the specified character span.
    /// </summary>
    /// <param name="value">The character span to create from, encoded as Mac OS Roman. Must be at most
    /// <see cref="Size"/> characters; a shorter value is padded with zero bytes.</param>
    /// <returns>The new <see cref="LegacyString4"/> instance.</returns>
    /// <exception cref="ArgumentException">Thrown when the value is longer than <see cref="Size"/> characters, or has a
    /// character that Mac OS Roman doesn't have.</exception>
    public static LegacyString4 FromString(ReadOnlySpan<char> value)
    {
        if (value.Length > Size)
        {
            throw new ArgumentException($"Value must be at most {Size} characters long.", nameof(value));
        }

        var result = new LegacyString4();
        var span = result.AsSpan();
        for (int i = 0; i < value.Length; i++)
        {
            if (!MacRoman.TryGetByte(value[i], out span[i]))
            {
                throw new ArgumentException($"Mac OS Roman has no character '{value[i]}'.", nameof(value));
            }
        }

        return result;
    }

    /// <summary>
    /// Implicitly converts the <see cref="LegacyString4"/> to a <see cref="string"/>.
    /// </summary>
    /// <param name="str">The <see cref="LegacyString4"/> instance.</param>
    /// <returns>The converted string.</returns>
    public static implicit operator string(LegacyString4 str) => str.ToString();

    /// <summary>
    /// Implicitly converts the <see cref="string"/> to a <see cref="LegacyString4"/>.
    /// </summary>
    /// <param name="str">The <see cref="string"/> instance.</param>
    /// <returns>The converted string.</returns>
    public static implicit operator LegacyString4(string str) => FromString(str);
}
