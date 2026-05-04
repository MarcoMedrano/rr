using Rr.Clipboard.Backends;
using Xunit;

namespace Rr.Clipboard.Tests;

public class Osc52ClipboardBackendTests
{
    private const char Esc = (char)0x1B;
    private const char Bel = (char)0x07;

    [Fact]
    public void TryCopy_writes_esc_open_52_c_base64_bel()
    {
        var sw = new StringWriter();
        var backend = new Osc52ClipboardBackend(sw);

        var ok = backend.TryCopy("hello world", out var error);

        Assert.True(ok);
        Assert.Null(error);
        var expectedB64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("hello world"));
        var expected = $"{Esc}]52;c;{expectedB64}{Bel}";
        Assert.Equal(expected, sw.ToString());
    }

    [Fact]
    public void Name_is_osc52()
    {
        var backend = new Osc52ClipboardBackend(TextWriter.Null);
        Assert.Equal("osc52", backend.Name);
    }

    [Fact]
    public void IsAvailable_always_true()
    {
        var backend = new Osc52ClipboardBackend(TextWriter.Null);
        Assert.True(backend.IsAvailable());
    }

    [Fact]
    public void TryCopy_throws_on_null_text()
    {
        var backend = new Osc52ClipboardBackend(TextWriter.Null);
        Assert.Throws<ArgumentNullException>(() => backend.TryCopy(null!, out _));
    }

    [Fact]
    public void Constructor_throws_on_null_sink()
    {
        Assert.Throws<ArgumentNullException>(() => new Osc52ClipboardBackend(null!));
    }
}
