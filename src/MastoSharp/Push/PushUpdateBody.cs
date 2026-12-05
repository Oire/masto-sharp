namespace Oire.MastoSharp.Push;

/// <summary>
/// The JSON body of <c>PUT /api/v1/push/subscription</c>: the new <c>data</c>, empty when it turns
/// every alert off and leaves the policy to the server's default.
/// </summary>
internal sealed record PushUpdateBody {
    public required PushDataBody Data { get; init; }
}
