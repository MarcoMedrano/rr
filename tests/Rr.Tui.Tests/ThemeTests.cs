using Rr.Tui;
using Xunit;

namespace Rr.Tui.Tests;

public class ThemeTests
{
    private const string NoColorVar = "NO_COLOR";

    private static void WithEnv(string name, string? value, Action body)
    {
        var saved = Environment.GetEnvironmentVariable(name);
        try
        {
            Environment.SetEnvironmentVariable(name, value);
            body();
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, saved);
        }
    }

    [Fact]
    public void Default_ColorEnabled_IsTrue()
    {
        Assert.True(Theme.Default.ColorEnabled);
    }

    [Fact]
    public void Default_TagColors_NpmIsBlue()
    {
        Assert.Equal("blue", Theme.Default.TagColors["npm"]);
    }

    [Fact]
    public void FromEnvironment_WithNoColorUnset_KeepsDefaults()
    {
        WithEnv(NoColorVar, null, () =>
        {
            var theme = Theme.FromEnvironment();
            Assert.True(theme.ColorEnabled);
            Assert.Equal(Theme.Default.TagColors, theme.TagColors);
        });
    }

    [Fact]
    public void FromEnvironment_WithNoColorSet_DisablesColor()
    {
        WithEnv(NoColorVar, "1", () =>
        {
            var theme = Theme.FromEnvironment();
            Assert.False(theme.ColorEnabled);
        });
    }

    [Fact]
    public void FromEnvironment_WithEmptyNoColor_KeepsColorEnabled()
    {
        WithEnv(NoColorVar, string.Empty, () =>
        {
            var theme = Theme.FromEnvironment();
            Assert.True(theme.ColorEnabled);
        });
    }
}
