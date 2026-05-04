namespace Rr.Protocol;

/// <summary>
/// Writes the verb-prefixed payload that the shell wrapper consumes.
/// Format: "<VERB>\n<command>\n" using LF regardless of platform.
/// </summary>
public sealed class ProtocolWriter
{
    private readonly TextWriter _stdout;

    public ProtocolWriter(TextWriter stdout)
    {
        ArgumentNullException.ThrowIfNull(stdout);
        _stdout = stdout;
    }

    public void WriteExec(string command) => WriteVerb("EXEC", command);

    public void WriteCopy(string command) => WriteVerb("COPY", command);

    public void WriteCancelled()
    {
        // Intentional no-op: cancellation produces empty stdout.
    }

    private void WriteVerb(string verb, string command)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrEmpty(command);

        _stdout.Write(verb);
        _stdout.Write('\n');
        _stdout.Write(command);
        _stdout.Write('\n');
    }
}
