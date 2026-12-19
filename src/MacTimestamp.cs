using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace MacTypes;

/// <summary>
/// A classic Mac OS date and time: an unsigned 32-bit count of seconds since midnight on 1 January 1904, as the
/// Toolbox's <c>GetDateTime</c> gives and MFS, HFS, MacBinary, BinHex and Disk Copy store.
/// </summary>
/// <remarks>
/// Classic Mac OS counts in the local time of the machine that wrote the value and records no time zone, so
/// <see cref="ToDateTime"/> gives a <see cref="DateTime"/> of <see cref="DateTimeKind.Unspecified"/> kind that holds
/// that wall-clock time. It is not UTC: don't pass it to <see cref="DateTime.ToLocalTime"/>. The count reaches from
/// 1904-01-01 00:00:00 to 2040-02-06 06:28:15.
/// </remarks>
public readonly struct MacTimestamp : IEquatable<MacTimestamp>, IComparable<MacTimestamp>, ISpanFormattable
{
    /// <summary>
    /// The size of a timestamp in bytes.
    /// </summary>
    public const int Size = 4;

    // 1904-01-01 00:00:00 in DateTime ticks. A literal, so the JIT folds it; a test checks it against the date.
    private const long EpochTicks = 600_527_520_000_000_000L;

    /// <summary>
    /// The earliest date a timestamp holds: 1904-01-01 00:00:00, the count 0.
    /// </summary>
    public static DateTime Epoch => new(EpochTicks, DateTimeKind.Unspecified);

    /// <summary>
    /// The earliest timestamp, 1904-01-01 00:00:00.
    /// </summary>
    public static MacTimestamp MinValue => default;

    /// <summary>
    /// The latest timestamp, 2040-02-06 06:28:15.
    /// </summary>
    public static MacTimestamp MaxValue => new(uint.MaxValue);

    /// <summary>
    /// Gets the number of seconds since midnight on 1 January 1904.
    /// </summary>
    public uint Value { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MacTimestamp"/> struct from its number of seconds.
    /// </summary>
    /// <param name="value">The number of seconds since midnight on 1 January 1904.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MacTimestamp(uint value)
    {
        Value = value;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MacTimestamp"/> struct from the first four bytes of a span, a
    /// big-endian number of seconds.
    /// </summary>
    /// <param name="data">The bytes, at least four.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="data"/> is shorter than four bytes.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public MacTimestamp(ReadOnlySpan<byte> data)
    {
        if (data.Length < Size)
        {
            ThrowTooShort(nameof(data));
        }

        Value = BinaryPrimitives.ReadUInt32BigEndian(data);
    }

    /// <summary>
    /// Creates a timestamp from a <see cref="DateTime"/>, dropping any fraction of a second.
    /// </summary>
    /// <param name="dateTime">The date and time. A <see cref="DateTimeKind.Local"/> or
    /// <see cref="DateTimeKind.Unspecified"/> value is taken as wall-clock time as it is; a
    /// <see cref="DateTimeKind.Utc"/> value is first converted to this machine's local time, as a Mac would have
    /// stored it.</param>
    /// <returns>The timestamp.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the date is before 1904-01-01 00:00:00 or after
    /// 2040-02-06 06:28:15.</exception>
    public static MacTimestamp FromDateTime(DateTime dateTime)
    {
        DateTime wallClock = dateTime.Kind == DateTimeKind.Utc ? dateTime.ToLocalTime() : dateTime;

        long ticks = wallClock.Ticks - EpochTicks;
        long seconds = ticks / TimeSpan.TicksPerSecond;
        if (ticks < 0 || seconds > uint.MaxValue)
        {
            ThrowOutOfRange(nameof(dateTime));
        }

        return new MacTimestamp((uint)seconds);
    }

    /// <summary>
    /// Creates a timestamp from a <see cref="DateTime"/>, if it is in the range a timestamp holds.
    /// </summary>
    /// <param name="dateTime">The date and time, taken as <see cref="FromDateTime"/> does.</param>
    /// <param name="result">The timestamp; <see cref="MinValue"/> when the date is out of range.</param>
    /// <returns><see langword="true"/> when the date is from 1904-01-01 00:00:00 to 2040-02-06 06:28:15.</returns>
    public static bool TryFromDateTime(DateTime dateTime, out MacTimestamp result)
    {
        DateTime wallClock = dateTime.Kind == DateTimeKind.Utc ? dateTime.ToLocalTime() : dateTime;

        long ticks = wallClock.Ticks - EpochTicks;
        long seconds = ticks / TimeSpan.TicksPerSecond;
        if (ticks < 0 || seconds > uint.MaxValue)
        {
            result = default;
            return false;
        }

        result = new MacTimestamp((uint)seconds);
        return true;
    }

    /// <summary>
    /// Writes the timestamp's four bytes, big-endian, to a span.
    /// </summary>
    /// <param name="destination">The destination, at least four bytes.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="destination"/> is shorter than four bytes.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteTo(Span<byte> destination)
    {
        if (destination.Length < Size)
        {
            ThrowTooShort(nameof(destination));
        }

        BinaryPrimitives.WriteUInt32BigEndian(destination, Value);
    }

    /// <summary>
    /// Converts the timestamp to the wall-clock time it holds.
    /// </summary>
    /// <returns>The date and time, of <see cref="DateTimeKind.Unspecified"/> kind.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public DateTime ToDateTime() => new(EpochTicks + Value * TimeSpan.TicksPerSecond, DateTimeKind.Unspecified);

    /// <summary>
    /// Converts a timestamp to the wall-clock time it holds, as <see cref="ToDateTime"/> does.
    /// </summary>
    /// <param name="timestamp">The timestamp.</param>
    public static implicit operator DateTime(MacTimestamp timestamp) => timestamp.ToDateTime();

    /// <inheritdoc/>
    public bool Equals(MacTimestamp other) => Value == other.Value;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is MacTimestamp other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => (int)Value;

    /// <inheritdoc/>
    public int CompareTo(MacTimestamp other) => Value.CompareTo(other.Value);

    /// <summary>
    /// Determines whether two timestamps are the same.
    /// </summary>
    /// <param name="left">The first timestamp.</param>
    /// <param name="right">The second timestamp.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    public static bool operator ==(MacTimestamp left, MacTimestamp right) => left.Value == right.Value;

    /// <summary>
    /// Determines whether two timestamps differ.
    /// </summary>
    /// <param name="left">The first timestamp.</param>
    /// <param name="right">The second timestamp.</param>
    /// <returns><see langword="true"/> when they differ.</returns>
    public static bool operator !=(MacTimestamp left, MacTimestamp right) => left.Value != right.Value;

    /// <summary>
    /// Determines whether one timestamp is earlier than another.
    /// </summary>
    /// <param name="left">The first timestamp.</param>
    /// <param name="right">The second timestamp.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is earlier.</returns>
    public static bool operator <(MacTimestamp left, MacTimestamp right) => left.Value < right.Value;

    /// <summary>
    /// Determines whether one timestamp is later than another.
    /// </summary>
    /// <param name="left">The first timestamp.</param>
    /// <param name="right">The second timestamp.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is later.</returns>
    public static bool operator >(MacTimestamp left, MacTimestamp right) => left.Value > right.Value;

    /// <summary>
    /// Determines whether one timestamp is earlier than or the same as another.
    /// </summary>
    /// <param name="left">The first timestamp.</param>
    /// <param name="right">The second timestamp.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is not later.</returns>
    public static bool operator <=(MacTimestamp left, MacTimestamp right) => left.Value <= right.Value;

    /// <summary>
    /// Determines whether one timestamp is later than or the same as another.
    /// </summary>
    /// <param name="left">The first timestamp.</param>
    /// <param name="right">The second timestamp.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is not earlier.</returns>
    public static bool operator >=(MacTimestamp left, MacTimestamp right) => left.Value >= right.Value;

    /// <summary>
    /// Formats the date and time with a <see cref="DateTime"/> format string.
    /// </summary>
    /// <param name="format">A standard or custom date and time format string.</param>
    /// <returns>The formatted date and time.</returns>
    public string ToString(string? format) => ToDateTime().ToString(format);

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider) => ToDateTime().ToString(format, formatProvider);

    /// <inheritdoc/>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
        ToDateTime().TryFormat(destination, out charsWritten, format.IsEmpty ? "s" : format, provider);

    /// <summary>
    /// Formats the date and time as ISO 8601 without a time zone, such as <c>1984-01-24T09:30:00</c>.
    /// </summary>
    /// <returns>The formatted date and time.</returns>
    public override string ToString() => ToDateTime().ToString("s");

    private static void ThrowTooShort(string paramName) =>
        throw new ArgumentException($"A timestamp takes {Size} bytes.", paramName);

    private static void ThrowOutOfRange(string paramName) =>
        throw new ArgumentOutOfRangeException(paramName, "The date must be from 1904-01-01 00:00:00 to 2040-02-06 06:28:15.");
}
