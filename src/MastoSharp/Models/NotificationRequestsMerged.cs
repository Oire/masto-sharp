namespace Oire.MastoSharp.Models;

/// <summary>
/// The body of <c>GET /api/v1/notifications/requests/merged</c> (<c>{"merged": true}</c>), which the
/// client unwraps into the flag alone.
/// </summary>
internal sealed record NotificationRequestsMerged {
    /// <summary>Gets whether every accepted request has been merged into the notifications.</summary>
    public bool Merged { get; init; }
}
