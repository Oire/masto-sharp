using System.Reflection;

namespace Oire.MastoSharp;

/// <summary>
/// Information about this build of the library: its version and the product token it sends to
/// servers.
/// </summary>
public static class MastoSharpInfo {
    private const string ProductName = "Oire.MastoSharp";

    /// <summary>
    /// Gets the library's informational version, as GitVersion stamped it on the assembly
    /// (for example <c>1.0.0</c>, or <c>1.1.0-feature.3</c> for an untagged build). It may carry
    /// <c>+</c> build metadata, such as the commit it was built from. <c>0.0.0</c> when the
    /// assembly carries no version.
    /// </summary>
    public static string Version { get; } = ReadVersion();

    /// <summary>
    /// Gets the default <c>User-Agent</c> product token, <c>Oire.MastoSharp/&lt;version&gt;</c>,
    /// with any <c>+</c> build metadata dropped from the version: servers and proxies log the
    /// header, and a commit hash there helps nobody. An application puts its own product token
    /// before this one.
    /// </summary>
    public static string UserAgent { get; } = $"{ProductName}/{WithoutBuildMetadata(Version)}";

    private static string ReadVersion() {
        var version = typeof(MastoSharpInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        return string.IsNullOrWhiteSpace(version) ? "0.0.0" : version;
    }

    internal static string WithoutBuildMetadata(string version) {
        var plus = version.IndexOf('+', StringComparison.Ordinal);

        return plus < 0 ? version : version[..plus];
    }
}
