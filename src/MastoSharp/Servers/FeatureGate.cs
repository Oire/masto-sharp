namespace Oire.MastoSharp.Servers;

/// <summary>
/// What a source says about one feature on one server other than Mastodon, for
/// <see cref="ServerFeatures"/>: the release that added it, a release known to have it, the release
/// that removed it, or that the server lacks it. Versions compare through
/// <see cref="ServerVersion.IsAtLeast"/>, so a prerelease and a git-describe build count as their
/// release.
/// </summary>
internal readonly record struct FeatureGate {
    private FeatureGate(FeatureGateKind kind, int major, int minor, int patch) {
        Kind = kind;
        Major = major;
        Minor = minor;
        Patch = patch;
    }

    /// <summary>Gets a gate for a feature the server does not have, in any version.</summary>
    public static FeatureGate Never { get; } = new(FeatureGateKind.Never, 0, 0, 0);

    /// <summary>Gets a gate for a feature every version of the server has.</summary>
    public static FeatureGate Always { get; } = new(FeatureGateKind.Since, 0, 0, 0);

    /// <summary>Gets what kind of gate this is.</summary>
    public FeatureGateKind Kind { get; }

    /// <summary>Gets the major number of the gate's version.</summary>
    public int Major { get; }

    /// <summary>Gets the minor number of the gate's version.</summary>
    public int Minor { get; }

    /// <summary>Gets the patch number of the gate's version.</summary>
    public int Patch { get; }

    /// <summary>
    /// A feature a release added: supported from that release, unsupported before it.
    /// </summary>
    public static FeatureGate Since(int major, int minor = 0, int patch = 0) =>
        new(FeatureGateKind.Since, major, minor, patch);

    /// <summary>
    /// A feature a source shows in a release without saying which release added it: supported from
    /// that release, unknown before it.
    /// </summary>
    public static FeatureGate KnownIn(int major, int minor = 0, int patch = 0) =>
        new(FeatureGateKind.KnownIn, major, minor, patch);

    /// <summary>
    /// A feature a release removed: unsupported from that release, unknown before it.
    /// </summary>
    public static FeatureGate RemovedIn(int major, int minor = 0, int patch = 0) =>
        new(FeatureGateKind.RemovedIn, major, minor, patch);

    /// <summary>Answers the gate for a server's version.</summary>
    /// <param name="version">The server's version, <see langword="null"/> when it reported none.</param>
    /// <returns>Whether the server supports the feature.</returns>
    public FeatureSupport Evaluate(ServerVersion? version) {
        if (Kind == FeatureGateKind.Never) {
            return FeatureSupport.Unsupported;
        }

        if (version is null) {
            return FeatureSupport.Unknown;
        }

        var reached = version.IsAtLeast(Major, Minor, Patch);

        return Kind switch {
            FeatureGateKind.Since => reached ? FeatureSupport.Supported : FeatureSupport.Unsupported,
            FeatureGateKind.KnownIn => reached ? FeatureSupport.Supported : FeatureSupport.Unknown,
            _ => reached ? FeatureSupport.Unsupported : FeatureSupport.Unknown,
        };
    }
}
