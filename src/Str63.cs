using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MacOSRoman;

namespace MacTypes;

/// <summary>
/// The Toolbox's <c>Str63</c>: a Pascal string of up to 63 bytes of Mac OS Roman text, such as a file name in a MacBinary or BinHex header or a Disk Copy image name, stored as
/// <see cref="Size"/> bytes without allocating. The first byte is the length and the text follows it.
/// </summary>
/// <remarks>
/// The bytes after the text, up to <see cref="Size"/>, are kept as they were read, so <see cref="AsReadOnlySpan"/>
/// gives back the bytes of a record unchanged; equality, hashing and comparison look only at the text.
/// </remarks>
[InlineArray(Size)]
public struct Str63 : ISpanFormattable, IEquatable<Str63>, IComparable<Str63>
{
    /// <summary>
    /// The most bytes of text the string holds.
    /// </summary>
    public const int Capacity = 63;

    /// <summary>
    /// The size of the string in bytes: its length byte and room for <see cref="Capacity"/> bytes of text.
    /// </summary>
    public const int Size = Capacity + 1;

    private byte _element0;

    /// <summary>
    /// Initializes a new instance of the <see cref="Str63"/> struct from a Pascal string's bytes: its length byte,
    /// then its text. Bytes after the text, up to <see cref="Size"/>, are kept; any after that are ignored.
    /// </summary>
    /// <param name="data">The bytes, starting with the length byte.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="data"/> is empty, its length byte is more than
    /// <see cref="Capacity"/>, or it is too short for the text the length byte counts.</exception>
    public Str63(ReadOnlySpan<byte> data)
    {
        FixedPascalString.Load(data, AsSpan(), nameof(data));
    }

    /// <summary>
    /// Creates a string from its text bytes, without a length byte.
    /// </summary>
    /// <param name="bytes">The text, at most <see cref="Capacity"/> bytes of Mac OS Roman.</param>
    /// <returns>The string.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="bytes"/> is longer than
    /// <see cref="Capacity"/> bytes.</exception>
    public static Str63 FromBytes(ReadOnlySpan<byte> bytes)
    {
        var result = new Str63();
        FixedPascalString.LoadBytes(bytes, result.AsSpan(), nameof(bytes));
        return result;
    }

    /// <summary>
    /// Creates a string from characters, encoded as Mac OS Roman.
    /// </summary>
    /// <param name="value">The characters, at most <see cref="Capacity"/>.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode with.</param>
    /// <returns>The string.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is longer than
    /// <see cref="Capacity"/> characters, or has a character that Mac OS Roman doesn't have.</exception>
    public static Str63 FromString(ReadOnlySpan<char> value, MacRomanVariant variant = MacRomanVariant.Original)
    {
        var result = new Str63();
        FixedPascalString.LoadString(value, result.AsSpan(), variant, nameof(value));
        return result;
    }

    /// <summary>
    /// Creates a string from characters, encoded as Mac OS Roman, if they fit.
    /// </summary>
    /// <param name="value">The characters.</param>
    /// <param name="result">The string; empty when the characters don't fit.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode with.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> has at most <see cref="Capacity"/> characters,
    /// all of which Mac OS Roman has.</returns>
    public static bool TryFromString(ReadOnlySpan<char> value, out Str63 result, MacRomanVariant variant = MacRomanVariant.Original)
    {
        result = default;
        if (FixedPascalString.TryLoadString(value, result.AsSpan(), variant))
        {
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Gets the length of the text in bytes: the length byte, or <see cref="Capacity"/> if the length byte is more.
    /// </summary>
    public readonly int Length
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Math.Min((int)this[0], Capacity);
    }

    /// <summary>
    /// Gets whether the string has no text.
    /// </summary>
    public readonly bool IsEmpty => this[0] == 0;

    /// <summary>
    /// Gets the text bytes, without the length byte.
    /// </summary>
    [UnscopedRef]
    public readonly ReadOnlySpan<byte> Bytes
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => FixedPascalString.GetBytes(AsReadOnlySpan());
    }

    /// <summary>
    /// Gets a span over all <see cref="Size"/> bytes: the length byte, the text, then the bytes after it.
    /// </summary>
    /// <returns>The span.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnscopedRef]
    public Span<byte> AsSpan() => MemoryMarshal.CreateSpan(ref _element0, Size);

    /// <summary>
    /// Gets a read-only span over all <see cref="Size"/> bytes: the length byte, the text, then the bytes after it.
    /// </summary>
    /// <returns>The span.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnscopedRef]
    public readonly ReadOnlySpan<byte> AsReadOnlySpan() => MemoryMarshal.CreateReadOnlySpan(ref Unsafe.AsRef(in _element0), Size);

    /// <summary>
    /// Decodes the text into a span of characters without allocating.
    /// </summary>
    /// <param name="destination">The destination.</param>
    /// <param name="charsWritten">The number of characters written; 0 when the destination is too short.</param>
    /// <param name="variant">Which version of Mac OS Roman to decode with.</param>
    /// <returns><see langword="true"/> when the destination had room for <see cref="Length"/> characters.</returns>
    public readonly bool TryFormat(Span<char> destination, out int charsWritten, MacRomanVariant variant = MacRomanVariant.Original) =>
        FixedPascalString.TryFormat(AsReadOnlySpan(), destination, out charsWritten, variant);

    /// <inheritdoc/>
    readonly bool ISpanFormattable.TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
        TryFormat(destination, out charsWritten);

    /// <inheritdoc/>
    readonly string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString();

    /// <summary>
    /// Decodes the text.
    /// </summary>
    /// <param name="variant">Which version of Mac OS Roman to decode with.</param>
    /// <returns>The text.</returns>
    public readonly string ToString(MacRomanVariant variant) => MacRoman.GetString(Bytes, variant);

    /// <inheritdoc/>
    public override readonly string ToString() => MacRoman.GetString(Bytes);

    /// <summary>
    /// Determines whether the text is the given characters, without allocating.
    /// </summary>
    /// <param name="other">The characters.</param>
    /// <param name="variant">Which version of Mac OS Roman to decode the text with.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    public readonly bool Equals(ReadOnlySpan<char> other, MacRomanVariant variant = MacRomanVariant.Original) =>
        FixedPascalString.Equals(AsReadOnlySpan(), other, variant);

    /// <summary>
    /// Determines whether the text is the given string, without allocating.
    /// </summary>
    /// <param name="other">The string.</param>
    /// <returns><see langword="true"/> when they are the same; <see langword="false"/> when
    /// <paramref name="other"/> is <see langword="null"/>.</returns>
    public readonly bool Equals(string? other) => other is not null && Equals(other.AsSpan());

    /// <summary>
    /// Determines whether the text is the given Mac OS Roman bytes.
    /// </summary>
    /// <param name="other">The bytes, without a length byte.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    public readonly bool Equals(ReadOnlySpan<byte> other) => Bytes.SequenceEqual(other);

    /// <summary>
    /// Determines whether two strings have the same text. The bytes after the text don't count.
    /// </summary>
    /// <param name="other">The other string.</param>
    /// <returns><see langword="true"/> when they have the same text.</returns>
    public readonly bool Equals(Str63 other) => Bytes.SequenceEqual(other.Bytes);

    /// <inheritdoc/>
    public override readonly bool Equals(object? obj) => obj is Str63 other && Equals(other);

    /// <inheritdoc/>
    public override readonly int GetHashCode() => FixedPascalString.GetHashCode(AsReadOnlySpan());

    /// <summary>
    /// Compares the text of two strings byte by byte, as an ordinal comparison of their Mac OS Roman bytes.
    /// </summary>
    /// <param name="other">The other string.</param>
    /// <returns>Less than 0 when this string comes first, 0 when they have the same text, and more than 0 when the
    /// other comes first.</returns>
    public readonly int CompareTo(Str63 other) => Bytes.SequenceCompareTo(other.Bytes);

    /// <summary>
    /// Determines whether two strings have the same text.
    /// </summary>
    /// <param name="left">The first string.</param>
    /// <param name="right">The second string.</param>
    /// <returns><see langword="true"/> when they have the same text.</returns>
    public static bool operator ==(Str63 left, Str63 right) => left.Equals(right);

    /// <summary>
    /// Determines whether two strings have different text.
    /// </summary>
    /// <param name="left">The first string.</param>
    /// <param name="right">The second string.</param>
    /// <returns><see langword="true"/> when their text differs.</returns>
    public static bool operator !=(Str63 left, Str63 right) => !left.Equals(right);

    /// <summary>
    /// Decodes the text of a string.
    /// </summary>
    /// <param name="value">The string.</param>
    public static implicit operator string(Str63 value) => value.ToString();

    /// <summary>
    /// Encodes characters as a string, as <see cref="FromString"/> does.
    /// </summary>
    /// <param name="value">The characters.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is longer than
    /// <see cref="Capacity"/> characters, or has a character that Mac OS Roman doesn't have.</exception>
    public static explicit operator Str63(string value) => FromString(value);
}
