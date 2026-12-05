using System.Globalization;

namespace Oire.MastoSharp.Http;

/// <summary>
/// Reads the rate-limit headers (<c>X-RateLimit-Limit</c>, <c>X-RateLimit-Remaining</c>,
/// <c>X-RateLimit-Reset</c>) and a 429's delay (<c>Retry-After</c>).
/// </summary>
internal static class RateLimitHeaders {
    private const string LimitHeader = "X-RateLimit-Limit";
    private const string RemainingHeader = "X-RateLimit-Remaining";
    private const string ResetHeader = "X-RateLimit-Reset";

    /// <summary>
    /// Reads the headers, or returns null when the limit or the remaining count is missing or not
    /// a number. The reset time is an ISO 8601 timestamp; one the library cannot read is left null.
    /// </summary>
    public static RateLimitStatus? Read(HttpResponseMessage response) {
        if (!TryReadInt(response, LimitHeader, out var limit)
            || !TryReadInt(response, RemainingHeader, out var remaining)) {
            return null;
        }

        DateTimeOffset? resetsAt = null;

        if (TryReadSingle(response, ResetHeader, out var reset)
            && DateTimeOffset.TryParse(
                reset, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)) {
            resetsAt = parsed;
        }

        return new RateLimitStatus(limit, remaining, resetsAt);
    }

    /// <summary>
    /// Gets how long to wait after a 429: <c>Retry-After</c> (seconds or a date) when present,
    /// else the time until the rate limit resets; never negative, null when neither is known.
    /// </summary>
    public static TimeSpan? ReadRetryAfter(
        HttpResponseMessage response, RateLimitStatus? rateLimit, TimeProvider timeProvider) {
        var retryAfter = response.Headers.RetryAfter;
        var now = timeProvider.GetUtcNow();

        if (retryAfter?.Delta is { } delta) {
            return NotNegative(delta);
        }

        if (retryAfter?.Date is { } date) {
            return NotNegative(date - now);
        }

        if (rateLimit?.ResetsAt is { } resetsAt) {
            return NotNegative(resetsAt - now);
        }

        return null;
    }

    private static TimeSpan NotNegative(TimeSpan delay) => delay < TimeSpan.Zero ? TimeSpan.Zero : delay;

    private static bool TryReadInt(HttpResponseMessage response, string name, out int value) {
        value = 0;

        return TryReadSingle(response, name, out var text)
            && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryReadSingle(HttpResponseMessage response, string name, out string value) {
        value = string.Empty;

        if (!response.Headers.TryGetValues(name, out var values)) {
            return false;
        }

        value = values.FirstOrDefault()?.Trim() ?? string.Empty;

        return value.Length > 0;
    }
}
