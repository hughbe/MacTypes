# MacTypes

A small, fast .NET library with the basic data types of the classic Macintosh Toolbox, which the formats of classic
Mac files and disks are built from:

- Pascal strings: a length, then that many bytes of Mac OS Roman text. `PascalString` reads and writes them in a
  span, and `Str15`, `Str27`, `Str31`, `Str32`, `Str63` and `Str255` hold one in a fixed size, as the Toolbox's types
  of those names do.
- `FourCharCode`, the Toolbox's `OSType` and `ResType`: four bytes that read as four characters, such as a file type
  (`TEXT`), a creator (`ttxt`) or a resource type (`STR#`).
- `MacTimestamp`: a date and time counted in seconds from midnight on 1 January 1904.

It is shared by the readers of classic Mac formats, such as
[HfsReader](https://github.com/hughbe/HfsReader), [MfsReader](https://github.com/hughbe/MfsReader),
[ResourceForkReader](https://github.com/hughbe/ResourceForkReader) and
[MacBinaryReader](https://github.com/hughbe/MacBinaryReader). Text is converted with
[MacOSRoman](https://github.com/hughbe/MacOSRoman).

## Features

- The fixed-size strings and `FourCharCode` are inline arrays: a `Str31` is 32 bytes and a `FourCharCode` is 4, with no
  allocation to read, compare or hash them
- A fixed-size string keeps its length byte, so its text can hold any byte, NUL included, and it keeps the bytes after
  the text, so a record read and written again is unchanged
- Equality, hashing and comparison look only at the text; `FourCharCode` compares as one 32-bit number
- Encoding refuses characters Mac OS Roman doesn't have and strings too long for their length, rather than replacing or
  cutting them
- Both versions of Mac OS Roman: byte 0xDB is ¤ by default, and € with `MacRomanVariant.Euro`
- `MacTimestamp` converts with integer arithmetic and keeps the wall-clock time that classic Mac OS stored

## Installation

```sh
dotnet add package MacTypes
```

## Usage

### Pascal strings

```csharp
using MacTypes;

byte[] data = [5, 0x43, 0x61, 0x66, 0x8E, 0xAA, 0xFF];
string name = PascalString.Read(data, out int bytesRead);   // "Café™", bytesRead 6

byte[] written = PascalString.GetBytes("Read Me");          // 07 52 65 61 64 20 4D 65

// Into a span, without allocating.
Span<byte> buffer = stackalloc byte[256];
int length = PascalString.Write("Read Me", buffer);

// A 'WSTR' resource has a 2-byte length.
string text = PascalString.Read(data, PascalLengthSize.Word);
```

`Read` throws `ArgumentException` when the data is shorter than the length says, and `TryRead` returns `false`.
`ReadBytes` gives the text without decoding it. `GetBytes`, `Write` and `GetByteCount` throw `ArgumentException` for a
string longer than its length can count (255 characters, or 65,535 with `PascalLengthSize.Word`) and for a character
Mac OS Roman doesn't have.

### Fixed-size Pascal strings

| Type     | Size | Used for                                                                  |
|----------|------|---------------------------------------------------------------------------|
| `Str15`  | 16   | File names in a volume's boot blocks                                      |
| `Str27`  | 28   | MFS and HFS volume names                                                  |
| `Str31`  | 32   | HFS file and folder names                                                 |
| `Str32`  | 33   | The Toolbox's `Str32`                                                     |
| `Str63`  | 64   | File names in MacBinary and BinHex headers, and Disk Copy image names     |
| `Str255` | 256  | MFS file names, and any Pascal string                                     |

```csharp
// From a record: the length byte, then the text.
var volumeName = new Str27(record.AsSpan(offset, Str27.Size));
Console.WriteLine(volumeName);               // "Macintosh HD"
int length = volumeName.Length;              // 12
ReadOnlySpan<byte> bytes = volumeName.Bytes; // the 12 bytes of text

// From a string, encoded as Mac OS Roman.
Str31 fileName = Str31.FromString("Read Me");
bool same = fileName.Equals("Read Me");      // true, without allocating

// Back into a record.
fileName.AsReadOnlySpan().CopyTo(destination);
```

The constructor takes the string's bytes as a record holds them, starting with the length byte, and throws
`ArgumentException` when the length byte is more than the type holds or the data is too short for it. `FromBytes`
takes the text without a length byte, and `FromString` and `TryFromString` encode characters. `AsSpan` and
`AsReadOnlySpan` give all the bytes: the length byte, the text and the bytes after it.

### Four-character codes

```csharp
var type = new FourCharCode(record.AsSpan(offset));   // reads the first four bytes
if (type == "TEXT")
{
    Console.WriteLine($"{type} is 0x{type.Value:X8}"); // TEXT is 0x54455854
}

FourCharCode creator = "ttxt";                        // from a string literal
creator.WriteTo(destination);

var resources = new Dictionary<FourCharCode, int> { ["STR#"] = 3 };
```

A code always has four characters. `FromString` and the conversion from `string` throw `ArgumentException` for any
other number of characters, or a character Mac OS Roman doesn't have; `TryFromString` returns `false`. A NUL byte
is a character like any other, so the code 0x00000000 is four NUL characters.

### Timestamps

```csharp
var modified = new MacTimestamp(record.AsSpan(offset));   // reads four big-endian bytes
DateTime when = modified.ToDateTime();                     // 1991-05-13 10:00:00, Unspecified kind

MacTimestamp now = MacTimestamp.FromDateTime(DateTime.Now);
now.WriteTo(destination);
```

Classic Mac OS stored the local time of the machine that wrote a date, with no time zone. `ToDateTime` gives that
wall-clock time as a `DateTime` of `Unspecified` kind; it is not UTC. `FromDateTime` takes a `Local` or `Unspecified`
value as it is and converts a `Utc` one to this machine's local time first. A timestamp holds dates from
1904-01-01 00:00:00 to 2040-02-06 06:28:15; `FromDateTime` throws `ArgumentOutOfRangeException` outside them and
`TryFromDateTime` returns `false`.

## Building and testing

```sh
dotnet build
dotnet test tests
dotnet run -c Release --project benchmarks -- --filter '*'
```

The benchmarks compare `Str31` and `FourCharCode` with the `String31` and `String4` types HfsReader and
ResourceForkReader had before this package.

## License

MIT. See [LICENSE](LICENSE).
