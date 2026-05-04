using Rr.Core;
using Rr.Detectors;
using Xunit;

namespace Rr.Detectors.Tests;

public sealed class GlobMatcherTests
{
    private static FileEntry File(string name, bool isDir = false) =>
        new(Name: name,
            FullPath: Path.Combine("C:\\x", name),
            Size: 0,
            IsDirectory: isDir);

    [Fact]
    public void IsMatch_StarExtension_MatchesCaseInsensitive()
    {
        Assert.True(GlobMatcher.IsMatch("*.tf", File("main.tf")));
        Assert.True(GlobMatcher.IsMatch("*.tf", File("MAIN.TF")));
    }

    [Fact]
    public void IsMatch_StarExtension_DoesNotMatchBareName()
    {
        Assert.False(GlobMatcher.IsMatch("*.tf", File("tfvars")));
    }

    [Fact]
    public void IsMatch_FilenamePrefix_ExactNameOnly()
    {
        Assert.True(GlobMatcher.IsMatch("filename:Rakefile", File("Rakefile")));
        Assert.True(GlobMatcher.IsMatch("filename:Rakefile", File("RAKEFILE")));
        Assert.False(GlobMatcher.IsMatch("filename:Rakefile", File("Rakefile.bak")));
    }

    [Fact]
    public void IsMatch_BareName_TreatedAsFilename()
    {
        Assert.True(GlobMatcher.IsMatch("Dockerfile", File("Dockerfile")));
        Assert.True(GlobMatcher.IsMatch("Dockerfile", File("dockerfile")));
        Assert.False(GlobMatcher.IsMatch("Dockerfile", File("Dockerfile.dev")));
    }

    [Fact]
    public void IsMatch_DirectoryEntry_NeverMatches()
    {
        Assert.False(GlobMatcher.IsMatch("*.tf", File("main.tf", isDir: true)));
        Assert.False(GlobMatcher.IsMatch("Dockerfile", File("Dockerfile", isDir: true)));
    }

    [Fact]
    public void IsMatch_NullPattern_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            GlobMatcher.IsMatch(null!, File("a.txt")));
    }

    [Fact]
    public void IsMatch_NullEntry_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            GlobMatcher.IsMatch("*.tf", null!));
    }

    [Fact]
    public void IsMatch_WhitespacePattern_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            GlobMatcher.IsMatch("   ", File("a.txt")));
    }
}
