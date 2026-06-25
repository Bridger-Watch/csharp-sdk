using BridgerBallistics.Transfer;
using Xunit;

namespace BridgerBallistics.Tests;

public class ImportUrlBuilderTests
{
    [Fact]
    public void PinnedSlotAddsSlotAndFilename()
    {
        var url = ImportUrlBuilder.Url("PAYLOAD", BridgerSlot.Slot2, "bdata2.json");
        Assert.StartsWith("bridgerwatch://import-ballistics?", url);
        Assert.Contains("slot=2", url);
        Assert.Contains("filename=bdata2.json", url);
        Assert.Contains("data=PAYLOAD", url);
    }

    [Fact]
    public void AutoSlotOmitsSlotAndFilename()
    {
        var url = ImportUrlBuilder.Url("PAYLOAD", BridgerSlot.Auto, ImportUrlBuilder.DefaultFilename(BridgerSlot.Auto));
        Assert.DoesNotContain("slot=", url);
        Assert.DoesNotContain("filename=", url);
        Assert.Contains("data=PAYLOAD", url);
    }

    [Fact]
    public void Base64SpecialCharsAreStrictlyEscaped()
    {
        var url = ImportUrlBuilder.Url("ab+/cd==", BridgerSlot.Slot0, "bdata0.json");
        Assert.Contains("data=ab%2B%2Fcd%3D%3D", url);
        Assert.DoesNotContain("+", url); // no bare plus a form-decoder would turn into a space
    }

    [Fact]
    public void DefaultFilenameFollowsSlotIndex()
    {
        Assert.Equal("bdata0.json", ImportUrlBuilder.DefaultFilename(BridgerSlot.Slot0));
        Assert.Equal("bdata3.json", ImportUrlBuilder.DefaultFilename(BridgerSlot.Slot3));
        Assert.Null(ImportUrlBuilder.DefaultFilename(BridgerSlot.Auto));
    }
}
