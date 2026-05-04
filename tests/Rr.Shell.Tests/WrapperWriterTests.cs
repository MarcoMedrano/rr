using Rr.Shell;
using Xunit;

namespace Rr.Shell.Tests;

public class WrapperWriterTests
{
    [Fact]
    public void Append_NoExistingFile_CreatesFileWithSnippet()
    {
        var fs = new FakeFileSystem();
        var writer = new WrapperWriter(fs);
        var path = "/home/dev/.bashrc";

        var result = writer.Append(path, ShellKind.Bash);

        Assert.True(fs.FileExists(path));
        Assert.Contains("# >>> rr", fs.Files[path]);
        Assert.Contains("# <<< rr <<<", fs.Files[path]);
        Assert.False(result.BlockReplaced);
    }

    [Fact]
    public void Append_ExistingFileWithoutBlock_AppendsAtEnd()
    {
        var fs = new FakeFileSystem();
        var path = "/home/dev/.bashrc";
        fs.Files[path] = "export PATH=/usr/local/bin:$PATH\nalias ll='ls -la'\n";
        var writer = new WrapperWriter(fs);

        var result = writer.Append(path, ShellKind.Bash);

        var content = fs.Files[path];
        Assert.StartsWith("export PATH=/usr/local/bin:$PATH\nalias ll='ls -la'\n", content);
        Assert.Contains("# >>> rr", content);
        // Ensure leading blank line separates original content from block.
        var idx = content.IndexOf("# >>> rr", StringComparison.Ordinal);
        Assert.True(idx >= 2 && content[idx - 1] == '\n' && content[idx - 2] == '\n',
            "Block should be preceded by a blank line.");
        Assert.False(result.BlockReplaced);
    }

    [Fact]
    public void Append_ExistingFileWithBlock_ReplacesInPlace()
    {
        var fs = new FakeFileSystem();
        var path = "/home/dev/.bashrc";
        var preamble = "export PATH=/usr/local/bin:$PATH\n";
        var oldBlock = "# >>> rr (managed — do not edit) >>>\necho stale\n# <<< rr <<<\n";
        var postamble = "alias ll='ls -la'\n";
        fs.Files[path] = preamble + oldBlock + postamble;
        var writer = new WrapperWriter(fs);

        var result = writer.Append(path, ShellKind.Bash);

        var content = fs.Files[path];
        Assert.True(result.BlockReplaced);
        Assert.StartsWith(preamble, content);
        Assert.EndsWith(postamble, content);
        Assert.DoesNotContain("echo stale", content);
        Assert.Contains("eval \"$cmd\"", content);
    }

    [Fact]
    public void Append_RunTwice_IsIdempotent()
    {
        var fs = new FakeFileSystem();
        var path = "/home/dev/.zshrc";
        fs.Files[path] = "alias g=git\n";
        var writer = new WrapperWriter(fs);

        writer.Append(path, ShellKind.Zsh);
        var afterFirst = fs.Files[path];
        writer.Append(path, ShellKind.Zsh);
        var afterSecond = fs.Files[path];

        Assert.Equal(afterFirst, afterSecond);
    }

    [Fact]
    public void Append_Cmd_UsesRemMarkers()
    {
        var fs = new FakeFileSystem();
        var path = "C:\\Users\\dev\\rr-init.cmd";
        var writer = new WrapperWriter(fs);

        writer.Append(path, ShellKind.Cmd);

        var content = fs.Files[path];
        Assert.Contains("rem >>> rr", content);
        Assert.Contains("rem <<< rr <<<", content);
        Assert.DoesNotContain("# >>> rr", content);
    }
}
