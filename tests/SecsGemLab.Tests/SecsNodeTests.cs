using SecsGemLab.Core.Definitions;
using SecsGemLab.Core.Secs;

namespace SecsGemLab.Tests;

public class SecsNodeTests
{
    [Fact]
    public void Factories_ProduceTheExpectedFormats()
    {
        Assert.Equal(ValueFormat.A, SecsNode.Ascii("abc").Format);
        Assert.Equal(ValueFormat.B, SecsNode.Binary(1, 2).Format);
        Assert.Equal(ValueFormat.U2, SecsNode.U2(7).Format);
        Assert.True(SecsNode.List().IsList);
    }

    [Fact]
    public void Count_CountsElementsOrChildren()
    {
        Assert.Equal(3, SecsNode.Ascii("abc").Count);
        Assert.Equal(2, SecsNode.U4(1u, 2u).Count);
        Assert.Equal(2, SecsNode.List(SecsNode.Ascii("a"), SecsNode.Ascii("b")).Count);
    }

    [Fact]
    public void Equality_ComparesValuesNotReferences()
    {
        Assert.Equal(SecsNode.U1(5), SecsNode.U1(5));
        Assert.NotEqual(SecsNode.U1(5), SecsNode.U2(5));
        Assert.NotEqual(SecsNode.U1(5), SecsNode.U1(6));
    }

    [Fact]
    public void Integer_RejectsValuesOutsideTheFormatRange()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => SecsNode.Integer(ValueFormat.U1, 300));
    }

    [Fact]
    public void Sml_RendersListsAndItems()
    {
        var frame = new SecsFrame(6, 11, true, SecsNode.List(SecsNode.U4(1u), SecsNode.Ascii("x")));

        var text = Sml.Format(frame);

        Assert.Contains("S6F11", text);
        Assert.Contains("W", text);
        Assert.Contains("U4", text);
        Assert.Contains("\"x\"", text);
    }
}
