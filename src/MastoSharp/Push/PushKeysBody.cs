namespace Oire.MastoSharp.Push;

/// <summary>The <c>keys</c> object of <see cref="PushEndpointBody"/>: the receiver's public key and auth secret.</summary>
internal sealed record PushKeysBody {
    public required string P256dh { get; init; }

    public required string Auth { get; init; }
}
