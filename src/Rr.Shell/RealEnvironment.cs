namespace Rr.Shell;

/// <summary>
/// Default <see cref="IEnvironment"/> implementation backed by <see cref="System.Environment"/>
/// and <see cref="OperatingSystem"/>.
/// </summary>
public sealed class RealEnvironment : IEnvironment
{
    public string? Get(string name) => Environment.GetEnvironmentVariable(name);

    public string GetUserHome() =>
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public bool IsWindows => OperatingSystem.IsWindows();
    public bool IsMacOS => OperatingSystem.IsMacOS();
}
