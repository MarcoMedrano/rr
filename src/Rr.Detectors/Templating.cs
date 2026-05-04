using System.Text;
using Rr.Core;

namespace Rr.Detectors;

/// <summary>
/// Substitutes <c>${file}</c>, <c>${dir}</c>, <c>${stem}</c>, and <c>${ext}</c>
/// placeholders inside a template string. Unknown placeholders are left
/// untouched.
/// <para>
/// Substituted values are wrapped in POSIX single quotes by default so that
/// the resulting command string is safe to pass to a POSIX shell
/// (bash/zsh/fish/pwsh) even when filesystem paths contain shell metacharacters
/// (e.g. <c>; rm -rf $HOME #.tf</c>). Embedded single quotes are escaped using
/// the canonical <c>'\''</c> sequence.
/// </para>
/// </summary>
public static class Templating
{
    public static string Apply(
        string template,
        FileEntry file,
        string cwd,
        bool quoteSubstitutions = true)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(cwd);

        if (template.Length == 0)
        {
            return template;
        }

        var sb = new StringBuilder(template.Length);
        var i = 0;
        while (i < template.Length)
        {
            // Find the next "${" starting at i.
            if (i + 1 < template.Length
                && template[i] == '$'
                && template[i + 1] == '{')
            {
                var end = template.IndexOf('}', i + 2);
                if (end > 0)
                {
                    var name = template.Substring(i + 2, end - (i + 2));
                    if (TryResolve(name, file, cwd, out var value))
                    {
                        sb.Append(quoteSubstitutions ? PosixQuote(value) : value);
                        i = end + 1;
                        continue;
                    }
                }
            }

            sb.Append(template[i]);
            i++;
        }

        return sb.ToString();
    }

    private static string PosixQuote(string value)
        => "'" + value.Replace("'", @"'\''") + "'";

    private static bool TryResolve(string name, FileEntry file, string cwd, out string value)
    {
        switch (name)
        {
            case "file":
                value = file.FullPath;
                return true;
            case "dir":
                value = Path.GetDirectoryName(file.FullPath) ?? cwd;
                return true;
            case "stem":
                value = Path.GetFileNameWithoutExtension(file.Name);
                return true;
            case "ext":
                value = Path.GetExtension(file.Name);
                return true;
            default:
                value = string.Empty;
                return false;
        }
    }
}
