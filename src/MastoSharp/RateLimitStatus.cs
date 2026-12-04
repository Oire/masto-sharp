namespace Oire.MastoSharp;

/// <summary>
/// A response's rate-limit headers: how many requests the current window allows, how many are
/// left, and when the window resets.
/// </summary>
/// <param name="Limit">The number of requests the window allows (<c>X-RateLimit-Limit</c>).</param>
/// <param name="Remaining">The number of requests left in the window (<c>X-RateLimit-Remaining</c>).</param>
/// <param name="ResetsAt">
/// When the window resets (<c>X-RateLimit-Reset</c>), or <see langword="null"/> when the server
/// sent no time the library could read.
/// </param>
public sealed record RateLimitStatus(int Limit, int Remaining, DateTimeOffset? ResetsAt);
