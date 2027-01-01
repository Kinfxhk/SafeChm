using Xunit;

namespace SafeChm.Tests;

public class ChmCacheTests
{
    private const string Root = @"C:\cache\abc\";

    [Fact]
    public void FailedExtraction_RemovesPartialFiles()
    {
        var parent = Directory.CreateTempSubdirectory();
        try
        {
            var dir = Path.Combine(parent.FullName, "book");
            Assert.Throws<InvalidDataException>(() => ChmCache.GetOrExtract(dir, root =>
            {
                File.WriteAllText(Path.Combine(root, "index.htm"), "partial");
                throw new InvalidDataException();
            }));
            Assert.Empty(parent.EnumerateFileSystemInfos());
        }
        finally { parent.Delete(true); }
    }

    [Fact]
    public void OverlappingExtractions_KeepFirstCompletedCopy()
    {
        var parent = Directory.CreateTempSubdirectory();
        try
        {
            var dir = Path.Combine(parent.FullName, "book");
            ChmCache.GetOrExtract(dir, first =>
            {
                var file = Path.Combine(first, "index.htm");
                File.WriteAllText(file, "slower");
                ChmCache.GetOrExtract(dir, second =>
                    File.WriteAllText(Path.Combine(second, "index.htm"), "faster"));
                Assert.True(File.Exists(file));
            });
            Assert.Equal("faster", File.ReadAllText(Path.Combine(dir, "index.htm")));
            Assert.Single(parent.EnumerateDirectories());
        }
        finally { parent.Delete(true); }
    }

    [Theory]
    [InlineData(@"..\evil.exe")]
    [InlineData(@"sub\..\..\evil.exe")]
    [InlineData(@"C:\Windows\evil.dll")]
    [InlineData(@"\evil.dll")]
    [InlineData("")]
    public void SafeTarget_RejectsEscapes(string name) => Assert.Null(ChmCache.SafeTarget(Root, name));

    [Theory]
    [InlineData("index.htm", @"C:\cache\abc\index.htm")]
    [InlineData(@"html\a.htm", @"C:\cache\abc\html\a.htm")]
    [InlineData(@"html\..\b.htm", @"C:\cache\abc\b.htm")]
    public void SafeTarget_AllowsInside(string name, string expected) => Assert.Equal(expected, ChmCache.SafeTarget(Root, name));
}
