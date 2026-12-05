namespace Oire.MastoSharp.Servers;

/// <summary>
/// Detection found a server, but not Mastodon's API on it: its NodeInfo document names its
/// software (Misskey, say), and no instance document answers. <see cref="Software"/> and
/// <see cref="RawVersion"/> say what was found, so the caller can tell the user.
/// </summary>
public sealed class MastodonApiNotSupportedException: MastodonException {
    /// <summary>Initializes the exception.</summary>
    /// <param name="software">The software the server runs.</param>
    /// <param name="softwareName">The software's name as the server reported it.</param>
    /// <param name="rawVersion">The version as the server reported it, or an empty string.</param>
    /// <param name="innerException">The failure of the last instance request, or <see langword="null"/>.</param>
    public MastodonApiNotSupportedException(
        ServerSoftware software, string softwareName, string rawVersion, Exception? innerException = null)
        : base(
            $"The server runs {(string.IsNullOrEmpty(softwareName) ? "software it does not name" : softwareName)}"
            + $"{(string.IsNullOrEmpty(rawVersion) ? string.Empty : " " + rawVersion)}, which does not serve "
            + "Mastodon's API.",
            innerException) {
        Software = software;
        SoftwareName = softwareName ?? string.Empty;
        RawVersion = rawVersion ?? string.Empty;
    }

    /// <summary>Gets the software the server runs, such as <see cref="ServerSoftware.Misskey"/>.</summary>
    public ServerSoftware Software { get; }

    /// <summary>Gets the software's name as the server reported it.</summary>
    public string SoftwareName { get; }

    /// <summary>Gets the version as the server reported it, or an empty string when it reported none.</summary>
    public string RawVersion { get; }
}
