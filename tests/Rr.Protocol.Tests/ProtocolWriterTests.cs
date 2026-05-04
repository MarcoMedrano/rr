using Xunit;

namespace Rr.Protocol.Tests;

public class ProtocolWriterTests
{
    [Fact]
    public void WriteExec_writes_verb_and_command_separated_by_lf()
    {
        var sw = new StringWriter();
        var writer = new ProtocolWriter(sw);

        writer.WriteExec("npm run build");

        Assert.Equal("EXEC\nnpm run build\n", sw.ToString());
    }

    [Fact]
    public void WriteCopy_writes_verb_and_command_separated_by_lf()
    {
        var sw = new StringWriter();
        var writer = new ProtocolWriter(sw);

        writer.WriteCopy("docker compose up -d");

        Assert.Equal("COPY\ndocker compose up -d\n", sw.ToString());
    }

    [Fact]
    public void WriteCancelled_writes_nothing()
    {
        var sw = new StringWriter();
        var writer = new ProtocolWriter(sw);

        writer.WriteCancelled();

        Assert.Equal(string.Empty, sw.ToString());
    }

    [Fact]
    public void WriteExec_throws_on_null_command()
    {
        var writer = new ProtocolWriter(new StringWriter());

        Assert.Throws<ArgumentNullException>(() => writer.WriteExec(null!));
    }

    [Fact]
    public void WriteExec_throws_on_empty_command()
    {
        var writer = new ProtocolWriter(new StringWriter());

        Assert.Throws<ArgumentException>(() => writer.WriteExec(string.Empty));
    }

    [Fact]
    public void WriteCopy_throws_on_null_command()
    {
        var writer = new ProtocolWriter(new StringWriter());

        Assert.Throws<ArgumentNullException>(() => writer.WriteCopy(null!));
    }

    [Fact]
    public void WriteCopy_throws_on_empty_command()
    {
        var writer = new ProtocolWriter(new StringWriter());

        Assert.Throws<ArgumentException>(() => writer.WriteCopy(string.Empty));
    }

    [Fact]
    public void Constructor_throws_on_null_stdout()
    {
        Assert.Throws<ArgumentNullException>(() => new ProtocolWriter(null!));
    }
}
