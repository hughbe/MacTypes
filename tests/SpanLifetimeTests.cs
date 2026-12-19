namespace MacTypes.Tests;

public class SpanLifetimeTests
{
    private readonly record struct Holder(Str31 Name);

    private readonly record struct CodeHolder(FourCharCode Code);

    [Fact]
    public void Bytes_OfTwoPropertyResults_AreSeparate()
    {
        var a = new Holder(Str31.FromString("Apple Extras"));
        var b = new Holder(Str31.FromString("About System"));
        Assert.False(a.Name.Bytes.SequenceEqual(b.Name.Bytes));
    }

    [Fact]
    public void AsReadOnlySpan_OfTwoPropertyResults_AreSeparate()
    {
        var a = new CodeHolder(FourCharCode.FromString("TEXT"));
        var b = new CodeHolder(FourCharCode.FromString("APPL"));
        Assert.False(a.Code.AsReadOnlySpan().SequenceEqual(b.Code.AsReadOnlySpan()));
    }
}
