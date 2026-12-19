using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using MacOSRoman;

namespace MacTypes;

/// <summary>
/// Reads and writes Pascal strings: a length, then that many bytes of Mac OS Roman text. The length is one byte, as in
/// the Toolbox's <c>Str255</c>, or a big-endian 2-byte word, as in a <c>'WSTR'</c> resource.
/// </summary>
public static class PascalString
{
    /// <summary>
    /// The longest string a one-byte length holds, in bytes.
    /// </summary>
    public const int MaxLength = byte.MaxValue;

    /// <summary>
    /// The longest string a 2-byte length holds, in bytes.
    /// </summary>
    public const int MaxWordLength = ushort.MaxValue;

    /// <summary>
    /// Reads the text bytes of a Pascal string, without decoding them.
    /// </summary>
    /// <param name="data">The data, starting with the string's length.</param>
    /// <param name="bytesRead">The number of bytes the string takes: its length and its text.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <returns>The text bytes, a slice of <paramref name="data"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="data"/> is too short for the length or for the
    /// text it counts.</exception>
    public static ReadOnlySpan<byte> ReadBytes(ReadOnlySpan<byte> data, out int bytesRead, PascalLengthSize lengthSize = PascalLengthSize.Byte)
    {
        if (!TryReadBytes(data, out ReadOnlySpan<byte> bytes, out bytesRead, lengthSize))
        {
            ThrowTooShort(data, lengthSize);
        }

        return bytes;
    }

    /// <summary>
    /// Reads the text bytes of a Pascal string, without decoding them, if the data holds all of it.
    /// </summary>
    /// <param name="data">The data, starting with the string's length.</param>
    /// <param name="bytes">The text bytes, a slice of <paramref name="data"/>; empty when the data is too short.</param>
    /// <param name="bytesRead">The number of bytes the string takes: its length and its text; 0 when the data is
    /// too short.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <returns><see langword="true"/> when <paramref name="data"/> holds the length and all the text it counts.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TryReadBytes(ReadOnlySpan<byte> data, out ReadOnlySpan<byte> bytes, out int bytesRead, PascalLengthSize lengthSize = PascalLengthSize.Byte)
    {
        int prefix = (int)lengthSize;
        if (data.Length >= prefix)
        {
            int length = lengthSize == PascalLengthSize.Byte ? data[0] : BinaryPrimitives.ReadUInt16BigEndian(data);
            if (length <= data.Length - prefix)
            {
                bytes = data.Slice(prefix, length);
                bytesRead = prefix + length;
                return true;
            }
        }

        bytes = default;
        bytesRead = 0;
        return false;
    }

    /// <summary>
    /// Reads a Pascal string.
    /// </summary>
    /// <param name="data">The data, starting with the string's length.</param>
    /// <param name="bytesRead">The number of bytes the string takes: its length and its text.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <param name="variant">Which version of Mac OS Roman to decode the text with.</param>
    /// <returns>The string.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="data"/> is too short for the length or for the
    /// text it counts.</exception>
    public static string Read(ReadOnlySpan<byte> data, out int bytesRead, PascalLengthSize lengthSize = PascalLengthSize.Byte, MacRomanVariant variant = MacRomanVariant.Original) =>
        MacRoman.GetString(ReadBytes(data, out bytesRead, lengthSize), variant);

    /// <summary>
    /// Reads a Pascal string.
    /// </summary>
    /// <param name="data">The data, starting with the string's length.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <param name="variant">Which version of Mac OS Roman to decode the text with.</param>
    /// <returns>The string.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="data"/> is too short for the length or for the
    /// text it counts.</exception>
    public static string Read(ReadOnlySpan<byte> data, PascalLengthSize lengthSize = PascalLengthSize.Byte, MacRomanVariant variant = MacRomanVariant.Original) =>
        Read(data, out _, lengthSize, variant);

    /// <summary>
    /// Reads a Pascal string, if the data holds all of it.
    /// </summary>
    /// <param name="data">The data, starting with the string's length.</param>
    /// <param name="value">The string; <see langword="null"/> when the data is too short.</param>
    /// <param name="bytesRead">The number of bytes the string takes: its length and its text; 0 when the data is
    /// too short.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <param name="variant">Which version of Mac OS Roman to decode the text with.</param>
    /// <returns><see langword="true"/> when <paramref name="data"/> holds the length and all the text it counts.</returns>
    public static bool TryRead(ReadOnlySpan<byte> data, [NotNullWhen(true)] out string? value, out int bytesRead, PascalLengthSize lengthSize = PascalLengthSize.Byte, MacRomanVariant variant = MacRomanVariant.Original)
    {
        if (TryReadBytes(data, out ReadOnlySpan<byte> bytes, out bytesRead, lengthSize))
        {
            value = MacRoman.GetString(bytes, variant);
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>
    /// Gets the number of bytes a string takes as a Pascal string: its length, then one byte for each character.
    /// </summary>
    /// <param name="value">The string.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode the text with.</param>
    /// <returns>The number of bytes.</returns>
    /// <exception cref="ArgumentException">Thrown when the string is longer than its length can count, or has a
    /// character that Mac OS Roman doesn't have.</exception>
    public static int GetByteCount(ReadOnlySpan<char> value, PascalLengthSize lengthSize = PascalLengthSize.Byte, MacRomanVariant variant = MacRomanVariant.Original)
    {
        Validate(value, GetMaxLength(lengthSize), variant, nameof(value));
        return (int)lengthSize + value.Length;
    }

    /// <summary>
    /// Writes a string as a Pascal string: its length, then its characters in Mac OS Roman.
    /// </summary>
    /// <param name="value">The string.</param>
    /// <param name="destination">The destination; at least <see cref="GetByteCount"/> bytes long.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode the text with.</param>
    /// <returns>The number of bytes written.</returns>
    /// <exception cref="ArgumentException">Thrown when the string is longer than its length can count, has a
    /// character that Mac OS Roman doesn't have, or doesn't fit in the destination.</exception>
    public static int Write(ReadOnlySpan<char> value, Span<byte> destination, PascalLengthSize lengthSize = PascalLengthSize.Byte, MacRomanVariant variant = MacRomanVariant.Original)
    {
        int byteCount = GetByteCount(value, lengthSize, variant);
        if (destination.Length < byteCount)
        {
            throw new ArgumentException($"The destination is too short: the string needs {byteCount} bytes.", nameof(destination));
        }

        WriteUnchecked(value, destination, lengthSize, variant);
        return byteCount;
    }

    /// <summary>
    /// Writes a string as a Pascal string, if it fits in the destination.
    /// </summary>
    /// <param name="value">The string.</param>
    /// <param name="destination">The destination.</param>
    /// <param name="bytesWritten">The number of bytes written; 0 when the string doesn't fit.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode the text with.</param>
    /// <returns><see langword="true"/> when the string was written; <see langword="false"/> when the destination is
    /// too short.</returns>
    /// <exception cref="ArgumentException">Thrown when the string is longer than its length can count, or has a
    /// character that Mac OS Roman doesn't have.</exception>
    public static bool TryWrite(ReadOnlySpan<char> value, Span<byte> destination, out int bytesWritten, PascalLengthSize lengthSize = PascalLengthSize.Byte, MacRomanVariant variant = MacRomanVariant.Original)
    {
        int byteCount = GetByteCount(value, lengthSize, variant);
        if (destination.Length < byteCount)
        {
            bytesWritten = 0;
            return false;
        }

        WriteUnchecked(value, destination, lengthSize, variant);
        bytesWritten = byteCount;
        return true;
    }

    /// <summary>
    /// Gets a string as a Pascal string: its length, then its characters in Mac OS Roman.
    /// </summary>
    /// <param name="value">The string.</param>
    /// <param name="lengthSize">The size of the string's length.</param>
    /// <param name="variant">Which version of Mac OS Roman to encode the text with.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="ArgumentException">Thrown when the string is longer than its length can count, or has a
    /// character that Mac OS Roman doesn't have.</exception>
    public static byte[] GetBytes(ReadOnlySpan<char> value, PascalLengthSize lengthSize = PascalLengthSize.Byte, MacRomanVariant variant = MacRomanVariant.Original)
    {
        byte[] result = GC.AllocateUninitializedArray<byte>(GetByteCount(value, lengthSize, variant));
        WriteUnchecked(value, result, lengthSize, variant);
        return result;
    }

    private static void WriteUnchecked(ReadOnlySpan<char> value, Span<byte> destination, PascalLengthSize lengthSize, MacRomanVariant variant)
    {
        if (lengthSize == PascalLengthSize.Byte)
        {
            destination[0] = (byte)value.Length;
        }
        else
        {
            BinaryPrimitives.WriteUInt16BigEndian(destination, (ushort)value.Length);
        }

        MacRoman.GetBytes(value, destination[(int)lengthSize..], variant);
    }

    private static int GetMaxLength(PascalLengthSize lengthSize) => lengthSize switch
    {
        PascalLengthSize.Byte => MaxLength,
        PascalLengthSize.Word => MaxWordLength,
        _ => throw new ArgumentOutOfRangeException(nameof(lengthSize), lengthSize, "The length is one or two bytes."),
    };

    // Checks that a string has at most maxLength characters, all of which Mac OS Roman has.
    internal static void Validate(ReadOnlySpan<char> value, int maxLength, MacRomanVariant variant, string paramName)
    {
        if (value.Length > maxLength)
        {
            ThrowTooLong(maxLength, paramName);
        }

        int unencodable = MacRoman.IndexOfUnencodable(value, variant);
        if (unencodable >= 0)
        {
            ThrowUnencodable(value[unencodable], unencodable, paramName);
        }
    }

    [DoesNotReturn]
    internal static void ThrowTooLong(int maxLength, string paramName) =>
        throw new ArgumentException($"The string can be at most {maxLength} characters.", paramName);

    [DoesNotReturn]
    internal static void ThrowUnencodable(char c, int index, string paramName) =>
        throw new ArgumentException($"Mac OS Roman has no character U+{(int)c:X4} ('{c}'), at index {index}.", paramName);

    [DoesNotReturn]
    private static void ThrowTooShort(ReadOnlySpan<byte> data, PascalLengthSize lengthSize)
    {
        if (data.Length < (int)lengthSize)
        {
            throw new ArgumentException($"The data is too short for a Pascal string's {(int)lengthSize}-byte length.", nameof(data));
        }

        throw new ArgumentException("The data is too short for the Pascal string its length counts.", nameof(data));
    }
}
