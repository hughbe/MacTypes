using System.Runtime.CompilerServices;
using System.Text;
using MacOSRoman;

namespace MacTypes;

/// <summary>
/// The work the fixed-size Pascal strings share. Each takes the string's whole storage: its length byte, then room
/// for <c>capacity</c> bytes of text.
/// </summary>
internal static class FixedPascalString
{
    // Copies a Pascal string's bytes into a fixed string's storage, after checking the length byte.
    public static void Load(ReadOnlySpan<byte> data, Span<byte> storage, string paramName)
    {
        int capacity = storage.Length - 1;
        if (data.IsEmpty)
        {
            throw new ArgumentException("The data is too short for a Pascal string's length byte.", paramName);
        }

        int length = data[0];
        if (length > capacity)
        {
            throw new ArgumentException($"The string's length byte is {length}, more than the {capacity} bytes the string holds.", paramName);
        }

        if (length >= data.Length)
        {
            throw new ArgumentException("The data is too short for the Pascal string its length byte counts.", paramName);
        }

        data[..Math.Min(data.Length, storage.Length)].CopyTo(storage);
    }

    // Sets a fixed string's storage to the given text bytes.
    public static void LoadBytes(ReadOnlySpan<byte> bytes, Span<byte> storage, string paramName)
    {
        int capacity = storage.Length - 1;
        if (bytes.Length > capacity)
        {
            throw new ArgumentException($"The string can be at most {capacity} bytes.", paramName);
        }

        storage[0] = (byte)bytes.Length;
        bytes.CopyTo(storage[1..]);
    }

    // Encodes a string into a fixed string's storage; false when it is too long or Mac OS Roman lacks a character.
    public static bool TryLoadString(ReadOnlySpan<char> value, Span<byte> storage, MacRomanVariant variant)
    {
        if (value.Length > storage.Length - 1 || !MacRoman.CanEncode(value, variant))
        {
            return false;
        }

        storage[0] = (byte)value.Length;
        MacRoman.GetBytes(value, storage[1..], variant);
        return true;
    }

    // Encodes a string into a fixed string's storage, throwing when it is too long or Mac OS Roman lacks a character.
    public static void LoadString(ReadOnlySpan<char> value, Span<byte> storage, MacRomanVariant variant, string paramName)
    {
        PascalString.Validate(value, storage.Length - 1, variant, paramName);
        storage[0] = (byte)value.Length;
        MacRoman.GetBytes(value, storage[1..], variant);
    }

    // The text bytes: the length byte, limited to the capacity, counts them.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ReadOnlySpan<byte> GetBytes(ReadOnlySpan<byte> storage) =>
        storage.Slice(1, Math.Min(storage[0], storage.Length - 1));

    public static bool TryFormat(ReadOnlySpan<byte> storage, Span<char> destination, out int charsWritten, MacRomanVariant variant)
    {
        ReadOnlySpan<byte> bytes = GetBytes(storage);
        if (destination.Length < bytes.Length)
        {
            charsWritten = 0;
            return false;
        }

        charsWritten = MacRoman.GetChars(bytes, destination, variant);
        return true;
    }

    public static bool Equals(ReadOnlySpan<byte> storage, ReadOnlySpan<char> other, MacRomanVariant variant)
    {
        ReadOnlySpan<byte> bytes = GetBytes(storage);
        if (bytes.Length != other.Length)
        {
            return false;
        }

        // Mac OS Roman is ASCII below 0x80, so compare the ASCII run with the vectorised Ascii.Equals and decode
        // only the bytes after it.
        int ascii = bytes.IndexOfAnyExceptInRange((byte)0, (byte)0x7F);
        if (ascii < 0)
        {
            return Ascii.Equals(bytes, other);
        }

        if (!Ascii.Equals(bytes[..ascii], other[..ascii]))
        {
            return false;
        }

        for (int i = ascii; i < bytes.Length; i++)
        {
            if (MacRoman.GetChar(bytes[i], variant) != other[i])
            {
                return false;
            }
        }

        return true;
    }

    public static int GetHashCode(ReadOnlySpan<byte> storage)
    {
        var hash = new HashCode();
        hash.AddBytes(GetBytes(storage));
        return hash.ToHashCode();
    }
}
