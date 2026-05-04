using System.Linq;
using Rr.Core;
using Rr.Detectors;
using Xunit;

namespace Rr.Detectors.Tests;

public sealed class TemplatingTests
{
    private static FileEntry MakeFile(string fullPath, string? name = null) =>
        new(Name: name ?? Path.GetFileName(fullPath),
            FullPath: fullPath,
            Size: 0,
            IsDirectory: false);

    [Fact]
    public void Apply_FilePlaceholder_SubstitutesFullPath()
    {
        var path = Path.Combine("C:\\x", "y.txt");
        var dir = Path.GetDirectoryName(path)!;
        var file = MakeFile(path);

        var result = Templating.Apply("echo ${file}", file, dir);

        Assert.Equal($"echo '{path}'", result);
    }

    [Fact]
    public void Apply_StemAndExtForCompoundExtension_UsesLastDot()
    {
        var file = MakeFile(Path.Combine("C:\\x", "foo.tar.gz"));

        var result = Templating.Apply("${stem}-${ext}", file, "C:\\x");

        Assert.Equal("'foo.tar'-'.gz'", result);
    }

    [Fact]
    public void Apply_DirPlaceholder_ReturnsContainingDirectory()
    {
        var path = Path.Combine("C:\\x", "y.txt");
        var dir = Path.GetDirectoryName(path)!;
        var file = MakeFile(path);

        var result = Templating.Apply("${dir}", file, "C:\\other");

        Assert.Equal($"'{dir}'", result);
    }

    [Fact]
    public void Apply_ExtForFileWithNoExtension_IsEmpty()
    {
        var file = MakeFile(Path.Combine("C:\\x", "Dockerfile"));

        var result = Templating.Apply("[${ext}]", file, "C:\\x");

        Assert.Equal("['']", result);
    }

    [Fact]
    public void Apply_UnknownPlaceholder_LeftUntouched()
    {
        var file = MakeFile(Path.Combine("C:\\x", "y.txt"));

        var result = Templating.Apply("${unknown}", file, "C:\\x");

        Assert.Equal("${unknown}", result);
    }

    [Fact]
    public void Apply_MultipleOccurrences_AllReplaced()
    {
        var file = MakeFile(Path.Combine("C:\\x", "y.txt"));

        var result = Templating.Apply("${stem}-${stem}", file, "C:\\x");

        Assert.Equal("'y'-'y'", result);
    }

    [Fact]
    public void Apply_AdjacentPlaceholders_ReconstructName()
    {
        var file = MakeFile(Path.Combine("C:\\x", "foo.cs"));

        var result = Templating.Apply("${stem}${ext}", file, "C:\\x");

        Assert.Equal("'foo''.cs'", result);
    }

    [Fact]
    public void Apply_NullTemplate_Throws()
    {
        var file = MakeFile(Path.Combine("C:\\x", "y.txt"));

        Assert.Throws<ArgumentNullException>(() =>
            Templating.Apply(null!, file, "C:\\x"));
    }

    [Fact]
    public void Apply_NullFile_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Templating.Apply("${file}", null!, "C:\\x"));
    }

    [Fact]
    public void Apply_NullCwd_Throws()
    {
        var file = MakeFile(Path.Combine("C:\\x", "y.txt"));

        Assert.Throws<ArgumentNullException>(() =>
            Templating.Apply("${file}", file, null!));
    }

    [Fact]
    public void Apply_SubstitutionIsSingleQuoted()
    {
        var file = new FileEntry("foo.txt", "/x/foo.txt", 0, false);

        var result = Templating.Apply("echo ${file}", file, "/x");

        Assert.Equal("echo '/x/foo.txt'", result);
    }

    [Fact]
    public void Apply_EmbeddedSingleQuote_IsPosixEscaped()
    {
        var file = new FileEntry("it's.txt", "/x/it's.txt", 0, false);

        var result = Templating.Apply("echo ${file}", file, "/x");

        // Materialized: echo '/x/it'\''s.txt'
        Assert.Equal("echo '/x/it'\\''s.txt'", result);
    }

    [Fact]
    public void Apply_MultipleSubstitutions_AllQuoted()
    {
        var file = new FileEntry("foo.tar.gz", "/x/foo.tar.gz", 0, false);

        var result = Templating.Apply("cp ${file} ${dir}/${stem}${ext}", file, "/x");

        // Each substitution is independently single-quoted.
        Assert.Equal(8, result.Count(c => c == '\''));
    }

    [Fact]
    public void Apply_QuoteSubstitutionsFalse_PreservesRawSubstitution()
    {
        var file = new FileEntry("foo.txt", "/x/foo.txt", 0, false);

        var result = Templating.Apply("echo ${file}", file, "/x", quoteSubstitutions: false);

        Assert.Equal("echo /x/foo.txt", result);
    }
}
