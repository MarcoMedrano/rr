using Rr.Core;

namespace Rr.Detectors;

public sealed class WorkspaceScanner
{
    public IReadOnlyList<FileEntry> Scan(string cwd)
    {
        ArgumentNullException.ThrowIfNull(cwd);
        ArgumentException.ThrowIfNullOrWhiteSpace(cwd);

        if (!Directory.Exists(cwd))
        {
            throw new DirectoryNotFoundException(
                $"Directory not found: '{cwd}'.");
        }

        var results = new List<FileEntry>();
        foreach (var entry in EnumerateSafe(cwd))
        {
            var fileEntry = TryStat(entry);
            if (fileEntry is not null)
            {
                results.Add(fileEntry);
            }
        }

        results.Sort(static (a, b) =>
            StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));

        return results;
    }

    // The enumerator itself can throw mid-iteration (e.g., the directory
    // listing loses access between entries). Mirror TryStat's per-entry
    // policy: surface DirectoryNotFoundException up-front (in Scan) and
    // return whatever entries we managed to read before the failure.
    // yield return cannot live inside a try block that also catches, so the
    // try wraps only the MoveNext call.
    private static IEnumerable<string> EnumerateSafe(string cwd)
    {
        using var enumerator = Directory
            .EnumerateFileSystemEntries(cwd, "*", SearchOption.TopDirectoryOnly)
            .GetEnumerator();

        while (true)
        {
            string current;
            try
            {
                if (!enumerator.MoveNext())
                {
                    yield break;
                }
                current = enumerator.Current;
            }
            catch (IOException)
            {
                yield break;
            }
            catch (UnauthorizedAccessException)
            {
                yield break;
            }

            yield return current;
        }
    }

    private static FileEntry? TryStat(string path)
    {
        try
        {
            var isDirectory = Directory.Exists(path);
            var size = isDirectory ? 0L : new FileInfo(path).Length;
            return new FileEntry(
                Name: Path.GetFileName(path),
                FullPath: Path.GetFullPath(path),
                Size: size,
                IsDirectory: isDirectory);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
