using System.Xml;

namespace Rr.Detectors.Builtin;

/// <summary>
/// AOT-safe reader for MSBuild project XML (<c>.csproj</c>, <c>.fsproj</c>,
/// <c>.vbproj</c>) using <see cref="XmlReader"/>. Used by
/// <see cref="DotnetDetector"/>; kept separate to keep that file under the
/// 200 LOC ceiling.
/// </summary>
internal static class DotnetProjectXmlReader
{
    /// <summary>
    /// Outcome of inspecting a project XML file.
    /// </summary>
    /// <param name="Parsed">
    /// <c>true</c> if the file was parseable; <c>false</c> if XML was malformed
    /// and the caller should skip the project entirely.
    /// </param>
    /// <param name="IsExecutable">
    /// <c>true</c> only when an explicit <c>&lt;OutputType&gt;Exe&lt;/OutputType&gt;</c>
    /// element (case-insensitive on the value) is present.
    /// </param>
    /// <param name="OutputTypeLine">
    /// 1-based line number of the <c>&lt;OutputType&gt;Exe&lt;/OutputType&gt;</c> element
    /// when <paramref name="IsExecutable"/> is <c>true</c>; otherwise <c>null</c>.
    /// Captured via <see cref="IXmlLineInfo"/> for AOT-safe line tracking.
    /// </param>
    public readonly record struct Result(bool Parsed, bool IsExecutable, int? OutputTypeLine = null);

    /// <summary>
    /// Inspects an MSBuild project file for an explicit
    /// <c>&lt;OutputType&gt;Exe&lt;/OutputType&gt;</c> element.
    /// </summary>
    /// <remarks>
    /// IO failures (<see cref="System.IO.IOException"/>,
    /// <see cref="System.UnauthorizedAccessException"/>) propagate to the caller
    /// — consistent with the NpmDetector policy. Only
    /// <see cref="XmlException"/> is treated as "skip this project".
    /// </remarks>
    public static Result Inspect(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var settings = new XmlReaderSettings
        {
            IgnoreComments = true,
            IgnoreWhitespace = false,   // must be false for IXmlLineInfo.LineNumber accuracy
            IgnoreProcessingInstructions = true,
            DtdProcessing = DtdProcessing.Prohibit,
            CloseInput = true,
        };

        try
        {
            using var stream = File.OpenRead(filePath);
            using var reader = XmlReader.Create(stream, settings);
            return ReadIsExecutable(reader);
        }
        catch (XmlException)
        {
            return new Result(Parsed: false, IsExecutable: false);
        }
    }

    private static Result ReadIsExecutable(XmlReader reader)
    {
        // Cast once; XmlReader.Create always returns a reader that implements IXmlLineInfo.
        var lineInfo = (IXmlLineInfo)reader;

        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element)
            {
                continue;
            }

            if (!string.Equals(reader.LocalName, "OutputType", StringComparison.Ordinal))
            {
                continue;
            }

            // Capture line before advancing past the element content.
            var line = lineInfo.HasLineInfo() ? lineInfo.LineNumber : (int?)null;

            // Read the inner text. ReadElementContentAsString advances past the
            // end element, so it's safe inside the outer Read() loop.
            var value = reader.ReadElementContentAsString();
            if (string.Equals(value?.Trim(), "Exe", StringComparison.OrdinalIgnoreCase))
            {
                return new Result(Parsed: true, IsExecutable: true, OutputTypeLine: line);
            }
        }

        return new Result(Parsed: true, IsExecutable: false);
    }
}
