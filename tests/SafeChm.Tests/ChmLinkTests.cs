using Xunit;

namespace SafeChm.Tests;

public class ChmLinkTests
{
    [Theory]
    [InlineData(@"docs\A B.htm?q=1#intro")]
    [InlineData("/docs/A%20B.htm?q=1#intro")]
    [InlineData("ms-its:My%20Book.chm::/docs/A%20B.htm?q=1#intro")]
    [InlineData(@"mk:@MSITStore:C:\help\My Book.CHM::\docs\A B.htm?q=1#intro")]
    [InlineData("ms-its:::/docs/A%20B.htm?q=1#intro")]
    public void Resolve_PreservesLocalUrlComponents(string link)
        => Assert.Equal("https://chm.local/docs/A%20B.htm?q=1#intro", ChmLink.Resolve(link, "My Book.chm"));

    [Theory]
    [InlineData("")]
    [InlineData("ms-its:Other.chm::/a.htm")]
    [InlineData("mk:@MSITStore:Other.chm::/a.htm")]
    [InlineData("ms-its:Book.chm")]
    [InlineData("https://example.com/a.htm")]
    [InlineData("//example.com/a.htm")]
    [InlineData("file:///a.htm")]
    public void Resolve_RejectsMissingOrNonLocalTargets(string link)
        => Assert.Null(ChmLink.Resolve(link, "Book.chm"));

    [Fact]
    public void LiteralFileNames_AreEscapedSeparatelyFromUrls()
    {
        Assert.Equal("https://chm.local/a%23b.htm#part", ChmLink.Resolve("a%23b.htm#part", "Book.chm"));
        Assert.Equal("https://chm.local/a%23b%2520.htm", ChmLink.FromFile("a#b%20.htm"));
    }
}
