using Rr.Shell;

namespace Rr.Shell.Tests;

internal sealed class FakeFileSystem : IFileSystem
{
    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Directories { get; } = new(StringComparer.Ordinal);

    public bool FileExists(string path) => Files.ContainsKey(path);

    public string ReadAllText(string path) => Files[path];

    public void WriteAllText(string path, string content) => Files[path] = content;

    public void CreateDirectory(string path) => Directories.Add(path);
}
