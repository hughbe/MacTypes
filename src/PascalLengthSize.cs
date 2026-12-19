namespace MacTypes;

/// <summary>
/// The size of a Pascal string's length, which comes before its text.
/// </summary>
public enum PascalLengthSize
{
    /// <summary>
    /// One byte, as in the Toolbox's <c>Str255</c> and a <c>'STR '</c> resource: at most 255 bytes of text.
    /// </summary>
    Byte = 1,

    /// <summary>
    /// A big-endian 2-byte word, as in a <c>'WSTR'</c> resource: at most 65,535 bytes of text.
    /// </summary>
    Word = 2,
}
