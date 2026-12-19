using System.Globalization;

namespace MacTypes.Tests;

public class MacTimestampTests
{
    [Fact]
    public void Epoch_Is1904()
    {
        Assert.Equal(new DateTime(1904, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), MacTimestamp.Epoch);
        Assert.Equal(MacTimestamp.Epoch, MacTimestamp.MinValue.ToDateTime());
        Assert.Equal(new DateTime(2040, 2, 6, 6, 28, 15), MacTimestamp.MaxValue.ToDateTime());
    }

    [Fact]
    public void Create_ReadsBigEndianSeconds()
    {
        var timestamp = new MacTimestamp([0x7C, 0x25, 0xB0, 0x80, 0xFF]);

        Assert.Equal(2_082_844_800u, timestamp.Value);
        Assert.Equal(new DateTime(1970, 1, 1), timestamp.ToDateTime());
        Assert.Throws<ArgumentException>("data", () => new MacTimestamp([1, 2, 3]));
    }

    [Fact]
    public void ToDateTime_IsWallClockTime()
    {
        DateTime dateTime = new MacTimestamp(0x9A6B5C40).ToDateTime();

        Assert.Equal(DateTimeKind.Unspecified, dateTime.Kind);
        DateTime converted = new MacTimestamp(0x9A6B5C40);
        Assert.Equal(dateTime, converted);
    }

    [Fact]
    public void FromDateTime_RoundTrips()
    {
        var dateTime = new DateTime(1984, 1, 24, 9, 30, 0);

        MacTimestamp timestamp = MacTimestamp.FromDateTime(dateTime);

        Assert.Equal(dateTime, timestamp.ToDateTime());
        Assert.Equal(MacTimestamp.MaxValue, MacTimestamp.FromDateTime(MacTimestamp.MaxValue.ToDateTime()));
        Assert.Equal(MacTimestamp.MinValue, MacTimestamp.FromDateTime(MacTimestamp.Epoch));
    }

    [Fact]
    public void FromDateTime_DropsFractions()
    {
        var dateTime = new DateTime(2000, 1, 1, 0, 0, 0).AddMilliseconds(999);

        Assert.Equal(new DateTime(2000, 1, 1), MacTimestamp.FromDateTime(dateTime).ToDateTime());
    }

    [Fact]
    public void FromDateTime_TakesLocalTimeForUtc()
    {
        var utc = new DateTime(1995, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(DateTime.SpecifyKind(utc.ToLocalTime(), DateTimeKind.Unspecified), MacTimestamp.FromDateTime(utc).ToDateTime());
    }

    [Fact]
    public void FromDateTime_OutOfRange_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>("dateTime", () => MacTimestamp.FromDateTime(new DateTime(1903, 12, 31, 23, 59, 59)));
        Assert.Throws<ArgumentOutOfRangeException>("dateTime", () => MacTimestamp.FromDateTime(new DateTime(2040, 2, 6, 6, 28, 16)));
        Assert.False(MacTimestamp.TryFromDateTime(new DateTime(1800, 1, 1), out MacTimestamp result));
        Assert.Equal(MacTimestamp.MinValue, result);
        Assert.True(MacTimestamp.TryFromDateTime(new DateTime(2000, 1, 1), out result));
        Assert.Equal(new DateTime(2000, 1, 1), result.ToDateTime());
    }

    [Fact]
    public void WriteTo_WritesBigEndian()
    {
        byte[] destination = new byte[5];

        new MacTimestamp(0x01020304).WriteTo(destination);

        Assert.Equal([1, 2, 3, 4, 0], destination);
        Assert.Throws<ArgumentException>("destination", () => new MacTimestamp(1).WriteTo(new byte[3]));
    }

    [Fact]
    public void Comparison()
    {
        var early = new MacTimestamp(1);
        var late = new MacTimestamp(2);

        Assert.True(early < late);
        Assert.True(early <= late);
        Assert.True(late > early);
        Assert.True(late >= early);
        Assert.True(early != late);
        Assert.False(early == late);
        Assert.True(early.CompareTo(late) < 0);
        Assert.Equal(new MacTimestamp(1), early);
        Assert.True(early.Equals((object)new MacTimestamp(1)));
        Assert.Equal(early.GetHashCode(), new MacTimestamp(1).GetHashCode());
    }

    [Fact]
    public void Formatting()
    {
        var timestamp = MacTimestamp.FromDateTime(new DateTime(1984, 1, 24, 9, 30, 0));

        Assert.Equal("1984-01-24T09:30:00", timestamp.ToString());
        Assert.Equal("1984", timestamp.ToString("yyyy"));
        Assert.Equal("24/01/1984", timestamp.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        Assert.Equal("[1984-01-24T09:30:00]", $"[{timestamp}]");
        Assert.Equal("[1984]", string.Create(CultureInfo.InvariantCulture, $"[{timestamp:yyyy}]"));
    }
}
