namespace Oire.MastoSharp.Servers;

/// <summary>The kinds of <see cref="FeatureGate"/>.</summary>
internal enum FeatureGateKind {
    /// <summary>The server does not have the feature, in any version.</summary>
    Never,

    /// <summary>Supported from a release, unsupported before it.</summary>
    Since,

    /// <summary>Supported from a release a source shows it in, unknown before it.</summary>
    KnownIn,

    /// <summary>Unsupported from the release that removed it, unknown before it.</summary>
    RemovedIn,
}
