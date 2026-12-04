namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/notifications/requests/accept</c> and <c>…/dismiss</c>: the
/// IDs of the requests (<c>{"id": […]}</c>).
/// </summary>
internal sealed record NotificationRequestIdsBody {
    public IReadOnlyList<string> Id { get; init; } = [];
}
