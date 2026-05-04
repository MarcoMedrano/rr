using Rr.Core;
using Rr.Detectors;
using Xunit;

namespace Rr.Detectors.Tests;

public sealed class WorkspaceScannerTests
{
    private static string CreateTempDir()
    {
        var path = Path.Combine(Path.GetTempPath(), "rr-detectors-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void SafeDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
            // best effort
        }
        catch (UnauthorizedAccessException)
        {
            // best effort
        }
    }

    [Fact]
    public void Scan_EmptyFolder_ReturnsEmptyList()
    {
        var dir = CreateTempDir();
        try
        {
            var scanner = new WorkspaceScanner();

            var result = scanner.Scan(dir);

            Assert.Empty(result);
        }
        finally
        {
            SafeDelete(dir);
        }
    }

    [Fact]
    public void Scan_FilesOnly_ReturnsAllFilesWithSizes()
    {
        var dir = CreateTempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "a.txt"), "hello");
            File.WriteAllText(Path.Combine(dir, "b.txt"), "world!!");

            var scanner = new WorkspaceScanner();
            var result = scanner.Scan(dir);

            Assert.Equal(2, result.Count);
            Assert.All(result, e => Assert.False(e.IsDirectory));
            var a = result.Single(e => e.Name == "a.txt");
            var b = result.Single(e => e.Name == "b.txt");
            Assert.Equal(5, a.Size);
            Assert.Equal(7, b.Size);
        }
        finally
        {
            SafeDelete(dir);
        }
    }

    [Fact]
    public void Scan_WithSubdirectories_ReturnsSubdirsAndDoesNotRecurse()
    {
        var dir = CreateTempDir();
        try
        {
            var subDir = Path.Combine(dir, "sub");
            Directory.CreateDirectory(subDir);
            File.WriteAllText(Path.Combine(subDir, "nested.txt"), "nested");
            File.WriteAllText(Path.Combine(dir, "top.txt"), "top");

            var scanner = new WorkspaceScanner();
            var result = scanner.Scan(dir);

            Assert.Equal(2, result.Count);
            var sub = result.Single(e => e.Name == "sub");
            Assert.True(sub.IsDirectory);
            Assert.Equal(0, sub.Size);
            Assert.DoesNotContain(result, e => e.Name == "nested.txt");
            Assert.Contains(result, e => e.Name == "top.txt" && !e.IsDirectory);
        }
        finally
        {
            SafeDelete(dir);
        }
    }

    [Fact]
    public void Scan_MixedFilesAndDirs_AreSortedCaseInsensitive()
    {
        var dir = CreateTempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "C.cs"), "x");
            Directory.CreateDirectory(Path.Combine(dir, "b"));
            File.WriteAllText(Path.Combine(dir, "A.txt"), "x");

            var scanner = new WorkspaceScanner();
            var result = scanner.Scan(dir);

            var names = result.Select(e => e.Name).ToArray();
            Assert.Equal(new[] { "A.txt", "b", "C.cs" }, names);
        }
        finally
        {
            SafeDelete(dir);
        }
    }

    [Fact]
    public void Scan_SortingDeterminism_NonAlphabeticalCreationOrder()
    {
        var dir = CreateTempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "b.txt"), "x");
            File.WriteAllText(Path.Combine(dir, "A.txt"), "x");
            File.WriteAllText(Path.Combine(dir, "c.txt"), "x");

            var scanner = new WorkspaceScanner();
            var result = scanner.Scan(dir);

            var names = result.Select(e => e.Name).ToArray();
            Assert.Equal(new[] { "A.txt", "b.txt", "c.txt" }, names);
        }
        finally
        {
            SafeDelete(dir);
        }
    }

    [Fact]
    public void Scan_NullCwd_ThrowsArgumentNullException()
    {
        var scanner = new WorkspaceScanner();
        Assert.Throws<ArgumentNullException>(() => scanner.Scan(null!));
    }

    [Fact]
    public void Scan_EmptyCwd_ThrowsArgumentException()
    {
        var scanner = new WorkspaceScanner();
        Assert.Throws<ArgumentException>(() => scanner.Scan(""));
    }

    [Fact]
    public void Scan_NonexistentCwd_ThrowsDirectoryNotFoundException()
    {
        var scanner = new WorkspaceScanner();
        var nonexistent = Path.Combine(Path.GetTempPath(), "rr-does-not-exist-" + Guid.NewGuid().ToString("N"));
        Assert.Throws<DirectoryNotFoundException>(() => scanner.Scan(nonexistent));
    }
}
