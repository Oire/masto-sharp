namespace Oire.MastoSharp.Servers;

/// <summary>
/// Whether a server supports a <see cref="ServerFeature"/>.
/// </summary>
public enum FeatureSupport {
    /// <summary>
    /// The library cannot tell: the server's software or version is unknown, or its documentation
    /// does not say. A caller may try the feature and handle the error.
    /// </summary>
    Unknown,

    /// <summary>The server supports the feature.</summary>
    Supported,

    /// <summary>The server does not support the feature.</summary>
    Unsupported,
}
