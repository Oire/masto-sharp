namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/emails/confirmations</c> that changes the address first
/// (<c>{"email": …}</c>).
/// </summary>
internal sealed record EmailConfirmationBody {
    public string Email { get; init; } = string.Empty;
}
